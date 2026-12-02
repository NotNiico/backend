# Despliegue de Optimeet

Publica el sistema completo en un servidor con Docker: la base, la API, el panel, la web de coworking, una bandeja de correos de prueba (MailHog) y un proxy (Caddy) que saca los certificados HTTPS solo.

| Servicio | Qué es | Dirección pública |
|---|---|---|
| `proxy` | Caddy: HTTPS y reparto por dominio | puertos 80 y 443 |
| `api` | API .NET 8 | `https://api.<dominio>` |
| `panel` | Panel de administración | `https://panel.<dominio>` |
| `coworking` | Web pública de coworking | `https://coworking.<dominio>` |
| `mail` | MailHog: recibe todos los correos, no entrega ninguno | `https://correo.<dominio>` (con usuario y clave) |
| `sql` | SQL Server 2022 | no se publica |

La base, las imágenes subidas, los correos y los certificados quedan en volúmenes de Docker: sobreviven a reinicios y a actualizaciones.

## Requisitos del servidor

- Procesador **x86 (Intel o AMD)**: SQL Server no corre en ARM.
- **4 GB de RAM** o más y 40 GB de disco.
- Ubuntu 24.04.
- Cuatro nombres de dominio apuntando a la IP del servidor: `api`, `panel`, `coworking` y `correo`.

## 1. Crear el servidor

Sirve cualquier proveedor de servidores virtuales. En DigitalOcean: "Create" > "Droplets", Ubuntu 24.04 (LTS) x64, plan Basic de 4 GB y 2 CPU, con una clave SSH. En "Networking" > "Firewalls", permitir solo los puertos 22, 80 y 443 de entrada y aplicarlo al servidor.

## 2. Apuntar los dominios

Crear cuatro registros A hacia la IP del servidor: `api`, `panel`, `coworking` y `correo`.

Sin dominio propio sirve [DuckDNS](https://www.duckdns.org): se elige un nombre (por ejemplo `optimeet`) y `api.optimeet.duckdns.org`, `panel.optimeet.duckdns.org`, etc. resuelven solos a la misma IP.

Los certificados se piden recién cuando los dominios ya apuntan al servidor, así que este paso va antes de levantar los servicios.

## 3. Preparar el servidor

```bash
ssh root@<IP>
curl -fsSL https://get.docker.com | sh
fallocate -l 2G /swapfile && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile
echo '/swapfile none swap sw 0 0' >> /etc/fstab
mkdir -p /opt/optimeet && cd /opt/optimeet
git clone -b dev https://github.com/<usuario>/backend.git
git clone -b dev https://github.com/<usuario>/admin-front.git
git clone -b dev https://github.com/<usuario>/coworking-front.git
```

Los tres repositorios tienen que quedar uno al lado del otro, con esos nombres de carpeta.

## 4. Configurar

```bash
cd /opt/optimeet/backend/deploy
cp .env.example .env
nano .env
```

| Variable | Valor |
|---|---|
| `SQL_PASSWORD` | Clave del usuario `sa`: 8 caracteres o más con mayúsculas, minúsculas y números. Sin `;`, `$` ni comillas. |
| `JWT_KEY` | Resultado de `openssl rand -hex 32` |
| `API_SITE`, `PANEL_SITE`, `COWORKING_SITE`, `MAIL_SITE` | Los cuatro dominios, sin `https://` |
| `API_URL`, `PANEL_URL`, `COWORKING_URL` | Los mismos, con `https://` y sin barra final |
| `GOOGLE_CLIENT_ID` | ID de cliente de Google. Vacío oculta el botón "Continuar con Google". |
| `MAIL_USER` | Usuario para entrar a la bandeja de correos |
| `MAIL_PASSWORD_HASH` | Resultado de `docker run --rm caddy:2-alpine caddy hash-password --plaintext '<clave>'`, entre comillas simples |

El archivo `.env` tiene secretos y no se sube al repositorio.

## 5. Levantar

```bash
docker compose up -d --build
./db.sh install
```

La primera vez tarda unos minutos: compila la API y los dos frentes. `db.sh install` crea la base, aplica el esquema y las migraciones y carga los datos de la entrega ([`../db/README.md`](../db/README.md#seed_entregasql)).

Para comprobar: `docker compose ps` muestra los seis servicios en "Up", y `https://panel.<dominio>` abre el login.

## 6. Google

En Google Cloud Console, en el cliente OAuth, agregar `https://coworking.<dominio>` a "Orígenes autorizados de JavaScript". Sin eso, el botón de Google muestra un error.

## Recargar los datos

La base queda publicada tal como se cargó y no se reinicia sola. Si alguna vez hace falta volver al estado inicial:

```bash
./db.sh reset
```

Borra la base y las imágenes subidas y vuelve a cargar los datos de la entrega con las fechas al día. Los correos de MailHog no se tocan.

## Actualizar el código

```bash
cd /opt/optimeet
git -C backend pull && git -C admin-front pull && git -C coworking-front pull
cd backend/deploy && docker compose up -d --build
```

Si la actualización trae una migración nueva, hay que aplicarla a mano o recargar la base con `./db.sh reset`.

## App móvil

El APK se genera con la dirección pública de la API:

```bash
EXPO_PUBLIC_API_URL=https://api.<dominio>/api
```

## Para tener en cuenta

- **Tarjetas de prueba.** La tabla "Tarjetas de prueba" solo aparece en desarrollo. En producción hay que conocerlas: `4242 4242 4242 4242` aprueba y `4000 0000 0000 0002` rechaza, con cualquier vencimiento futuro y cualquier código.
- **Correos.** Nada sale a internet: todo queda en MailHog. Los enlaces de activación, invitación y recuperación se abren desde esa bandeja.
- **Mapa de la web de coworking.** Usa Stadia Maps, que fuera de `localhost` pide registrar el dominio en una cuenta gratuita.
- **Swagger** no se publica en producción.
- **Registros.** `docker compose logs -f api` muestra los de la API.

## Probar el despliegue en la máquina local

Con estos valores en `.env` el proxy atiende sin HTTPS en el puerto 8088:

```
API_SITE=http://api.localhost:80
PANEL_SITE=http://panel.localhost:80
COWORKING_SITE=http://coworking.localhost:80
MAIL_SITE=http://correo.localhost:80
API_URL=http://api.localhost:8088
PANEL_URL=http://panel.localhost:8088
COWORKING_URL=http://coworking.localhost:8088
HTTP_PORT=8088
HTTPS_PORT=8443
```
