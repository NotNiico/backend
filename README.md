# Optimeet — Backend (Web App API)

API REST que da soporte a todo el ecosistema **Optimeet**: el panel web de administración (`admin-front`), la app mobile de empleados (`mobile-front`) y la web pública de coworking (`coworking-front`). Gestiona organizaciones, usuarios, espacios, recursos, reservas, aprobaciones, check-ins y tarifas de coworking, con autenticación JWT y aislamiento multi-tenant por organización.

---

## Descripción del proyecto

Optimeet es una plataforma de **gestión y reserva de espacios y recursos** para organizaciones (salas de reuniones, equipamiento, espacios de coworking). El backend expone una API que:

- Autentica usuarios con JWT + refresh tokens y maneja invitaciones/activación de cuentas.
- Permite a los empleados (vía app mobile) reservar espacios/recursos y confirmar su asistencia (check-in) desde la app.
- Permite a los administradores (vía panel web) gestionar espacios, recursos, usuarios, aprobaciones, tarifas y ver el dashboard.
- Aísla todos los datos por `organizationId` extraído del token (multi-tenancy).

---

## Arquitectura técnica resumida

Clean Architecture en cuatro proyectos (.NET 8), bajo `src/`:

```
src/
├── Api/              # Capa de presentación: Controllers, Middleware, Program.cs,
│                     # configuración (appsettings), Swagger, CORS, JSON converters
├── Application/      # DTOs e interfaces de servicios/casos de uso
├── Domain/           # Entidades de negocio, Enums e interfaces de repositorios
└── Infrastructure/   # Implementaciones: repositorios (Dapper + SQL Server),
                      # Auth (JWT/BCrypt), Services (Email), TypeHandlers
```

| Capa | Responsabilidad |
|------|-----------------|
| `Domain` | Modelo de negocio puro (entidades, enums, contratos de repositorio). Sin dependencias externas. |
| `Application` | DTOs e interfaces de servicios. Orquesta reglas de negocio. |
| `Infrastructure` | Acceso a datos con **Dapper** (SQL manual sobre SQL Server), JWT, hashing BCrypt, envío de emails. |
| `Api` | Controllers HTTP, middleware de manejo de errores, autenticación/autorización, Swagger. |

**Flujo de autenticación:** login → JWT (120 min) + refresh token (7 días). El JWT incluye los claims `userId`, `organizationId` y `role`. Ante un `401`, el cliente renueva con `POST /auth/refresh`. Cambiar la contraseña (`PUT /users/me/password`) o restablecerla (`POST /auth/reset-password`) revoca todos los refresh tokens del usuario; el cambio devuelve un par nuevo para el dispositivo que lo hizo.

**Multi-tenancy:** todos los listados y operaciones se filtran por `organizationId` del token. Nunca se envía `organizationId` en el body.

**Controllers principales:** `Auth`, `Users`, `Spaces`, `Resources`, `Reservations`, `Approvals`, `Checkins`, `Coworking`, `CoworkingRates`, `Dashboard`, `Admin`.

---

## Librerías principales utilizadas

| Librería | Uso |
|----------|-----|
| **ASP.NET Core 8** (`Microsoft.NET.Sdk.Web`) | Framework web / Web API |
| **Dapper** `2.1.72` | Micro-ORM, queries SQL manuales |
| **Microsoft.Data.SqlClient** `7.0.0` | Driver de SQL Server |
| **Microsoft.AspNetCore.Authentication.JwtBearer** `8.0.8` | Autenticación JWT Bearer |
| **BCrypt.Net-Next** `4.1.0` | Hash de contraseñas |
| **Swashbuckle.AspNetCore** `6.7.3` | Documentación Swagger / OpenAPI |

---

## Requisitos previos

- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- [**SQL Server 2022 o posterior**](https://www.microsoft.com/sql-server/sql-server-downloads) (Express, Developer o LocalDB) con una base llamada `BUSINESS_MANAGEMENT_DB`. La tabla `LedgerEntries` usa [tablas de libro mayor](https://learn.microsoft.com/sql/relational-databases/security/ledger/ledger-overview) (`LEDGER = ON`), que no existen en versiones anteriores: con SQL Server 2019 el dump falla.
- [**sqlcmd**](https://learn.microsoft.com/sql/tools/sqlcmd/sqlcmd-utility) o **SSMS** para ejecutar los scripts de la base.

---

## Cómo instalar dependencias

Desde la carpeta `backend/`:

```powershell
dotnet restore
```

Esto restaura los paquetes NuGet de los cuatro proyectos definidos en `Backend.sln`.

---

## Base de datos

La base se arma con ocho scripts, en este orden:

| Orden | Script | Qué hace |
|-------|--------|----------|
| 1 | [`db/schema.sql`](db/schema.sql) | Crea 20 tablas con sus claves, índices y restricciones, y carga los cuatro planes (Demo, Lite, Pro y Premium). No trae otros datos. |
| 2 | [`migrations/18_payouts.sql`](migrations/18_payouts.sql) | Crea `PayoutAccounts` y `Payouts` y agrega `LedgerEntries.PayoutId`. El dump no los incluye. |
| 3 | [`migrations/19_payout_notices.sql`](migrations/19_payout_notices.sql) | Crea `PayoutNotices`. El dump no la incluye. |
| 4 | [`migrations/23_google_sign_in.sql`](migrations/23_google_sign_in.sql) | Agrega `Users.GoogleSubject`, que vincula cada usuario con su cuenta de Google. El dump no la incluye. |
| 5 | [`migrations/24_organization_archive.sql`](migrations/24_organization_archive.sql) | Agrega `Organizations.ArchivedAt`, que marca las organizaciones quitadas del panel. El dump no la incluye. |
| 6 | [`migrations/26_target_archive.sql`](migrations/26_target_archive.sql) | Agrega `Spaces.ArchivedAt` y `Resources.ArchivedAt`, que marcan los espacios y recursos quitados del panel. El dump no las incluye. |
| 7 | [`migrations/27_payout_notice_nothing_due.sql`](migrations/27_payout_notice_nothing_due.sql) | Permite registrar en `PayoutNotices` que un período no tuvo saldo para liquidar. El dump no la incluye. |
| 8 | [`db/seed_roles.sql`](db/seed_roles.sql) | Carga los cuatro roles con los `Id` que usa el código (`RoleType`): 1 Administrador, 2 Empleado, 3 EmpleadoExterno, 4 SuperAdmin. |

Los ocho se pueden volver a ejecutar sin romper nada: las migraciones avisan si los cambios ya estaban aplicados y el seed no duplica roles.

### Pasos

Desde la carpeta `backend/`, con autenticación de Windows (`-E`). Si tu servidor es una instancia con nombre, reemplazá `localhost` por su nombre, por ejemplo `localhost\SQLEXPRESS`:

```powershell
sqlcmd -S localhost -E -C -Q "CREATE DATABASE BUSINESS_MANAGEMENT_DB COLLATE Modern_Spanish_CI_AS"
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i db\schema.sql
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i migrations\18_payouts.sql
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i migrations\19_payout_notices.sql
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i migrations\23_google_sign_in.sql
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i migrations\24_organization_archive.sql
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i migrations\26_target_archive.sql
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i migrations\27_payout_notice_nothing_due.sql
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i db\seed_roles.sql
```

`-C` acepta el certificado local del servidor, `-b` corta ante el primer error e `-I` activa `QUOTED_IDENTIFIER`, que necesitan los índices filtrados.

> También podés abrir cada archivo en **SSMS**, **DBeaver** o **Azure Data Studio**, elegir la base `BUSINESS_MANAGEMENT_DB` y ejecutarlo, respetando el orden.

Al terminar, la base tiene 23 tablas y los cuatro roles:

```powershell
sqlcmd -S localhost -E -C -d BUSINESS_MANAGEMENT_DB -Q "SELECT COUNT(*) AS Tablas FROM sys.tables; SELECT Id, Name FROM Roles"
```

Por último, revisá la cadena de conexión (`ConnectionStrings:DefaultConnection`) según tu servidor (ver [Variables de entorno necesarias](#variables-de-entorno-necesarias)).

### Datos de prueba (opcional)

Para desarrollo o para ejecutar los casos de prueba, [`db/seed_demo.sql`](db/seed_demo.sql) carga tres organizaciones con sus usuarios, espacios, recursos, tarifas y movimientos. Va después de los ocho scripts de arriba y necesita `-f 65001` para leer bien las tildes:

```powershell
sqlcmd -S localhost -E -C -b -I -f 65001 -d BUSINESS_MANAGEMENT_DB -i db\seed_demo.sql
```

El seed no crea las suscripciones de sus organizaciones. Después de cargarlo, ejecutá la migración 20, que les asigna Premium de cortesía a las organizaciones que no tienen una:

```powershell
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i migrations\20_subscriptions.sql
```

| Rol | Email | Contraseña | Organización |
|-----|-------|-----------|--------------|
| SuperAdmin | superadmin@optimeet.com | Super#2026 | — |
| Administrador | admin@empresa1.com | Admin#2026 | Apple |
| Empleado | employee@empresa1.com | Empleado#2026 | Apple |
| Empleado | employee2@empresa1.com | Empleado2#2026 | Apple |
| Empleado (desactivado) | employee3@empresa1.com | Empleado3#2026 | Apple |
| Administrador | admin@empresa2.com | AdminB#2026 | Microsoft |
| Empleado | employee@empresa2.com | EmpleadoB#2026 | Microsoft |
| Administrador | admin@empresa3.com | AdminC#2026 | Google |
| Cliente coworking | externo@test.com | Cliente#2026 | — |
| Cliente coworking | externo2@test.com | Cliente2#2026 | — |

> Solo para entornos de desarrollo o de prueba: las contraseñas son públicas. Como incluye un SuperAdmin, con este seed la API no crea el de `SuperAdmin:Email`. El detalle de lo que carga está en [`db/README.md`](db/README.md#seed_demosql).

### Datos de la entrega

[`db/seed_entrega.sql`](db/seed_entrega.sql) carga la base con la que se entrega y se demuestra el sistema: ocho organizaciones en estados de suscripción distintos, sus usuarios, espacios, recursos, tres semanas de reservas, ventas de coworking, una liquidación y la facturación de los planes. Son los datos que usan los casos de prueba. Va sobre una base recién creada, después de los ocho scripts de arriba, y **no se combina con `seed_demo.sql`**: si la base ya tiene organizaciones, corta sin cargar nada.

```powershell
sqlcmd -S localhost -E -C -b -I -f 65001 -d BUSINESS_MANAGEMENT_DB -i db\seed_entrega.sql
```

Crea las suscripciones por su cuenta, así que no hace falta ejecutar la migración 20.

| Rol | Email | Contraseña | Organización |
|-----|-------|-----------|--------------|
| SuperAdmin | superadmin@optimeet.com | Super#2026 | — |
| Administrador | admin@apple.com | Admin#2026 | Apple (Premium, activa) |
| Empleado | employee@apple.com, employee2@apple.com | Empleado#2026 | Apple |
| Empleado (desactivado) | employee3@apple.com | Empleado#2026 | Apple |
| Empleado (invitación pendiente) | employee4@apple.com | — | Apple |
| Administrador | admin@microsoft.com | Admin#2026 | Microsoft (Premium de cortesía) |
| Empleado | employee@microsoft.com | Empleado#2026 | Microsoft |
| Administrador | admin@cartier.com | Admin#2026 | Cartier (Pro, activa) |
| Empleado | employee@cartier.com | Empleado#2026 | Cartier |
| Administrador | admin@balenciaga.com | Admin#2026 | Balenciaga (Lite, activa) |
| Empleado | employee@balenciaga.com | Empleado#2026 | Balenciaga |
| Administrador | admin@prada.com | Admin#2026 | Prada (Lite, pago atrasado) |
| Administrador | admin@gucci.com | Admin#2026 | Gucci (Demo, prueba por vencer) |
| Administrador | admin@samsung.com | Admin#2026 | Samsung (Lite, suspendida) |
| Empleado | employee@samsung.com | Empleado#2026 | Samsung |
| Administrador | admin@nokia.com | Admin#2026 | Nokia (desactivada) |
| Cliente coworking | cliente1@example.com, cliente2@example.com, cliente3@example.com | Cliente#2026 | — |

> Todos los usuarios de un mismo rol comparten contraseña y las contraseñas son públicas: si la instancia queda expuesta, conviene cambiarlas después de la demostración. Los correos de las organizaciones usan dominios de empresas reales; para que la API no les escriba, hay que dejar `Email:SmtpHost` vacío o apuntarlo a un servidor de pruebas. El detalle de lo que carga está en [`db/README.md`](db/README.md#seed_entregasql).

### Primer usuario

Sin datos de prueba, la base no trae usuarios. El primero es el **SuperAdmin**, que la API crea sola en el primer arranque a partir de `SuperAdmin:Email` y `SuperAdmin:Password` (ver [SuperAdmin inicial](#superadmin-inicial)). Desde el panel, el SuperAdmin crea las organizaciones y su primer administrador, y los administradores invitan a los empleados.

### Carpeta `migrations/` (histórico)

Los scripts de [`migrations/`](migrations/) son el **historial de cambios** del esquema. Del 01 al 17 y del 20 al 22 ya están incluidos en `db/schema.sql` y no hay que ejecutarlos. El 18, el 19, el 23, el 24, el 26 y el 27 todavía no están en el dump y hay que ejecutarlos (pasos de arriba). El 25 es un cambio de nombre que el dump ya trae.

---

## Variables de entorno necesarias

La configuración no sensible vive en `src/Api/appsettings.json`. Los **secretos NO se versionan**: en `appsettings.json` quedan vacíos y se cargan vía **user-secrets** (desarrollo) o **variables de entorno** en formato `Seccion__Clave` (producción).

> ⚠️ **`Jwt:Key` es obligatoria.** La app no arranca si está vacía (falla con un error claro en el inicio). Configurala antes de correr — ver [Configuración de secretos](#configuración-de-secretos).

| Clave | Descripción | Ejemplo | Secreto |
|-------|-------------|---------|---------|
| `ConnectionStrings:DefaultConnection` | Cadena de conexión a SQL Server | `Server=localhost;Database=BUSINESS_MANAGEMENT_DB;Trusted_Connection=True;TrustServerCertificate=True;` | Si usa usuario/clave |
| `Jwt:Key` | Clave secreta para firmar el JWT (mín. ~32 bytes). **Obligatoria.** | `<clave aleatoria base64>` | **Sí** |
| `Jwt:Issuer` | Emisor del token | `Optimeet` | No |
| `Jwt:Audience` | Audiencia del token | `OptimeetUsers` | No |
| `Jwt:ExpirationMinutes` | Vigencia del access token (minutos) | `120` | No |
| `Jwt:RefreshTokenExpiryDays` | Vigencia del refresh token (días) | `7` | No |
| `Email:SmtpHost` | Host SMTP para envío de emails (invitaciones, reset). Si queda vacío, los correos no se envían y se escriben en el log de la API. | `smtp.tuproveedor.com` | No |
| `Email:SmtpPort` | Puerto SMTP | `587` | No |
| `Email:UseSsl` | Si la conexión SMTP usa SSL/TLS | `true` | No |
| `Email:Username` | Usuario SMTP. Solo se usa si hay `Email:ApiKey`; por defecto `apikey` | `apikey` | No |
| `Email:From` | Remitente | `noreply@optimeet.com` | No |
| `Email:FromName` | Nombre del remitente | `Optimeet` | No |
| `Email:ApiKey` | Contraseña o API key del servidor SMTP (si aplica) | — | **Sí** |
| `Frontend:BaseUrl` | URL base del panel web (links de activación y de reset de empleados y admins) | `http://localhost:5173` | No |
| `Frontend:CoworkingBaseUrl` | URL base de la web pública de coworking (link de reset de los usuarios externos) | `http://localhost:5174` | No |
| `Proxy:TrustForwardedHeaders` | Con `true`, la API toma la IP y el protocolo reales de los encabezados `X-Forwarded-For` y `X-Forwarded-Proto`. Activarlo solo si la API está detrás de un proxy o balanceador: sin esto, el límite de pedidos por IP trata a todos los usuarios como uno solo | `false` | No |
| `Google:ClientId` | ID de cliente de OAuth de Google para el ingreso con Google en la web de coworking. Tiene que ser el mismo que `VITE_GOOGLE_CLIENT_ID` del `coworking-front`. Vacío: el ingreso con Google queda deshabilitado | — | No |
| `SuperAdmin:Email` | Email del SuperAdmin que se crea al arrancar si no hay ninguno. Ver [SuperAdmin inicial](#superadmin-inicial). | `admin@tudominio.com` | No |
| `SuperAdmin:Password` | Contraseña temporal de ese SuperAdmin (8 a 64 caracteres) | — | **Sí** |
| `SuperAdmin:FullName` | Nombre del SuperAdmin (opcional, por defecto `Super Admin`) | `Equipo Optimeet` | No |
| `Payments:DefaultCommissionPercent` | Comisión de la plataforma para las organizaciones sin comisión propia | `15` | No |
| `Payments:SimulatedLatencyMs` | Demora simulada de la pasarela de pagos, en milisegundos | `1500` | No |
| `Geocoding:BaseUrl` | Servicio de geocodificación (opcional, por defecto Nominatim de OpenStreetMap) | `https://nominatim.openstreetmap.org/` | No |
| `Geocoding:UserAgent` | User-Agent que se envía a ese servicio (opcional) | `Optimeet/1.0 (support@optimeet.com)` | No |

---

## Configuración de secretos

Los secretos (como `Jwt:Key`) **no están en el repositorio**. La app no arranca si `Jwt:Key` está vacía.

> 🔑 **¿De dónde sale `<clave-segura>`?** No se saca de ningún lado del repo: **la generás vos**. Es un valor aleatorio que crea quien instala/despliega el proyecto, y **cada entorno tiene la suya** (tu máquina, la de otro dev, producción → claves distintas). Generá una con el bloque [Generar una clave aleatoria](#generar-una-clave-aleatoria) y reemplazá `<clave-segura>` por ese valor en los comandos de abajo. Es un secreto: no lo compartas ni lo subas al repo.

Hay dos formas de cargarla; elegí una.

### Opción A — Variable de entorno (recomendada)

Funciona en cualquier entorno y es la más simple. **Ojo con la sintaxis según la consola** y el **doble guion bajo** (`Jwt__Key` ≡ `Jwt:Key`):

**CMD** (símbolo del sistema):
```cmd
set "Jwt__Key=<clave-segura>"
dotnet run --project src/Api
```

**PowerShell**:
```powershell
$env:Jwt__Key = "<clave-segura>"
dotnet run --project src/Api
```

**Permanente** (queda en tu usuario de Windows; abrí una consola nueva después):
```cmd
setx Jwt__Key "<clave-segura>"
```

> En producción se inyecta igual, por variable de entorno (`Jwt__Key`, `Email__ApiKey`, etc.).

### Opción B — user-secrets (solo desarrollo)

El proyecto `Api` ya tiene un `UserSecretsId`. Guarda el secreto fuera del repo, en el perfil del usuario, y **solo se carga en entorno `Development`**:

```powershell
dotnet user-secrets set "Jwt:Key" "<clave-segura>" --project src/Api
```

> Si configuraste el secret pero la app sigue diciendo que falta `Jwt:Key`, casi siempre es un build viejo sin el atributo `UserSecretsId`: pará la app y recompilá limpio (`dotnet build src/Api --no-incremental`). Si el problema persiste, usá la **Opción A**.

### Generar una clave aleatoria

En PowerShell:
```powershell
$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Convert]::ToBase64String($bytes)
```

### `Email:ApiKey` — secreto de un tercero

A diferencia de `Jwt:Key` (que **generás vos**), `Email:ApiKey` **te la da tu proveedor de email** (SendGrid, Mailgun, Amazon SES, etc.). Se obtiene desde el panel de ese servicio, no se genera localmente. Solo hace falta si tu servidor SMTP pide autenticación. Lo que decide si se envían correos reales es `Email:SmtpHost`: si está vacío, la API no envía nada y escribe cada correo (asunto, contenido y links de invitación o de reset) en su log, y la app funciona igual. Cargala igual que los demás secretos, por entorno:

```cmd
set "Email__ApiKey=<api-key-de-tu-proveedor>"
```

> El `Email:SmtpHost`, `Email:From`, etc. son configuración no sensible y pueden ir en `appsettings.json`; solo la `ApiKey` es secreta.

### Connection string en producción

El valor de `appsettings.json` usa `Trusted_Connection=True` (autenticación de Windows, sin credenciales) y es solo un default para desarrollo local. Si en producción la base usa **usuario y contraseña**, la connection string pasa a ser un secreto: **no la pongas en `appsettings.json`** — cargala por entorno igual que la `Jwt:Key`:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=...;Database=BUSINESS_MANAGEMENT_DB;User Id=...;Password=...;TrustServerCertificate=True;"
```

### SuperAdmin inicial

En una base nueva no hay SuperAdmin, y sin él no se pueden dar de alta organizaciones. La API lo crea sola al arrancar si **no existe ningún usuario con rol SuperAdmin** y están configurados `SuperAdmin:Email` y `SuperAdmin:Password`:

```powershell
$env:SuperAdmin__Email = "<tu-email>"
$env:SuperAdmin__Password = "<contraseña-temporal>"
dotnet run --project src/Api
```

- Se crea **sin organización** y con contraseña temporal: el primer ingreso al panel obliga a cambiarla.
- Es idempotente: si ya hay un SuperAdmin no hace nada, aunque las variables sigan cargadas. Igual conviene borrar `SuperAdmin__Password` después del primer arranque.
- Si el email ya pertenece a otro usuario, no lo convierte en SuperAdmin: lo informa en el log y sigue.
- Necesita que la tabla `Roles` tenga el rol `SuperAdmin` con `Id = 4` (`RoleType.SuperAdmin`), que carga [`db/seed_roles.sql`](db/seed_roles.sql).

---

## Cómo correr el proyecto en local

Asegurate primero de haber configurado `Jwt:Key` (ver [Configuración de secretos](#configuración-de-secretos)). Luego, desde `backend/`:

```powershell
dotnet run --project src/Api
```

La API queda disponible (por defecto) en:

- **HTTP/HTTPS:** según `src/Api/Properties/launchSettings.json`
- **Swagger UI** (solo en entorno `Development`): `/swagger`

**CORS:** la API acepta pedidos desde las dos URL configuradas en `Frontend:BaseUrl` (`admin-front`) y `Frontend:CoworkingBaseUrl` (`coworking-front`), que por defecto son `http://localhost:5173` y `http://localhost:5174`. Para publicar o usar otro puerto alcanza con cambiar esas dos claves; no hay que tocar código.

### Acceso desde un dispositivo físico (app mobile / Expo Go)

Por defecto el server escucha solo en `localhost`, así que un celular en la misma red no lo alcanza. Para exponerlo en la red local, hay que estar parado en `src/Api` y especificá la interfaz `0.0.0.0`:

```powershell
dotnet run --urls "http://0.0.0.0:5247"
```

Luego apuntá la app mobile a la IP local de tu PC (`ipconfig` → IPv4), p. ej. `http://192.168.0.13:5247/api`. Más detalle en el [README de mobile-front](../mobile-front/README.md).

Build de release:

```powershell
dotnet build -c Release
```

---

## Estructura del repositorio

```
backend/
├── Backend.sln           # Solución con los 4 proyectos
├── src/
│   ├── Api/
│   ├── Application/
│   ├── Domain/
│   └── Infrastructure/
├── db/
│   ├── schema.sql        # Dump del esquema (sin datos), paso 1 del setup
│   ├── seed_roles.sql    # Los cuatro roles, último paso del setup
│   ├── seed_demo.sql     # Datos de prueba opcionales (organizaciones, usuarios, espacios...)
│   └── seed_entrega.sql  # Datos de la entrega y de la demostración, sobre una base vacía
└── migrations/           # Historial de cambios; el 18, el 19, el 23, el 24, el 26 y el 27 forman parte del setup
```
