# Optimeet — Backend (Web App API)

API REST que da soporte a todo el ecosistema **Optimeet**: el panel web de administración (`admin-front`) y la app mobile de empleados (`mobile-front`). Gestiona organizaciones, usuarios, espacios, recursos, reservas, aprobaciones, check-ins y tarifas de coworking, con autenticación JWT y aislamiento multi-tenant por organización.

---

## Descripción del proyecto

Optimeet es una plataforma de **gestión y reserva de espacios y recursos** para organizaciones (salas de reuniones, equipamiento, espacios de coworking). El backend expone una API que:

- Autentica usuarios con JWT + refresh tokens y maneja invitaciones/activación de cuentas.
- Permite a los empleados (vía app mobile) reservar espacios/recursos y hacer check-in con QR.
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
| **Microsoft.EntityFrameworkCore** `8.0.8` | Referenciado (migraciones / tooling) — el acceso a datos en runtime usa Dapper |

---

## Requisitos previos

- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- **SQL Server** (LocalDB, Express o instancia completa) con una base llamada `BUSINESS_MANAGEMENT_DB`.

---

## Cómo instalar dependencias

Desde la carpeta `backend/`:

```powershell
dotnet restore
```

Esto restaura los paquetes NuGet de los cuatro proyectos definidos en `Backend.sln`.

---

## Base de datos

La base se levanta a partir de un único dump SQL ([`db/schema.sql`](db/schema.sql)) que contiene el esquema completo (tablas, claves, índices) más un seed mínimo (roles y usuarios de prueba). **No hace falta correr migraciones.**

### Pasos

1. Crear la base en tu instancia de SQL Server:

   ```sql
   CREATE DATABASE BUSINESS_MANAGEMENT_DB;
   ```

2. Ejecutar el dump sobre esa base.

   > También podés abrir `db/schema.sql` en **DBeaver**, **SSMS** o **Azure Data Studio**, seleccionar la base `BUSINESS_MANAGEMENT_DB` y ejecutar el script.

3. Verificá la cadena de conexión en `appsettings.json` (`ConnectionStrings:DefaultConnection`) según tu servidor.

### Usuario de ejemplo

El seed incluye un administrador para poder loguearte de entrada:

| Email | Contraseña | Rol |
|-------|-----------|-----|
| admin@optimeet.com | 123456 | `Administrador` |
| employee@optimeet.com | 123456 | `Empleado` |
| admin@bookly.com | 123456 | `Administrador` |
| employee@bookly.com | 123456 | `Empleado` |

### Carpeta `migrations/` (histórico)

Los scripts de [`migrations/`](migrations/) quedan como **referencia del historial de cambios** del esquema. Ya están todos incluidos en `db/schema.sql`, así que **no es necesario ejecutarlos** para un setup nuevo.

---

## Variables de entorno necesarias

La configuración no sensible vive en `src/Api/appsettings.json` (y `appsettings.Development.json`). Los **secretos NO se versionan**: en `appsettings.json` quedan vacíos y se cargan vía **user-secrets** (desarrollo) o **variables de entorno** en formato `Seccion__Clave` (producción).

> ⚠️ **`Jwt:Key` es obligatoria.** La app no arranca si está vacía (falla con un error claro en el inicio). Configurala antes de correr — ver [Configuración de secretos](#configuración-de-secretos).

| Clave | Descripción | Ejemplo | Secreto |
|-------|-------------|---------|---------|
| `ConnectionStrings:DefaultConnection` | Cadena de conexión a SQL Server | `Server=localhost;Database=BUSINESS_MANAGEMENT_DB;Trusted_Connection=True;TrustServerCertificate=True;` | Si usa usuario/clave |
| `Jwt:Key` | Clave secreta para firmar el JWT (mín. ~32 bytes). **Obligatoria.** | `<clave aleatoria base64>` | **Sí** |
| `Jwt:Issuer` | Emisor del token | `Optimeet` | No |
| `Jwt:Audience` | Audiencia del token | `OptimeetUsers` | No |
| `Jwt:ExpirationMinutes` | Vigencia del access token (minutos) | `120` | No |
| `Jwt:RefreshTokenExpiryDays` | Vigencia del refresh token (días) | `7` | No |
| `Email:SmtpHost` | Host SMTP para envío de emails (invitaciones, reset) | `smtp.tuproveedor.com` | No |
| `Email:SmtpPort` | Puerto SMTP | `587` | No |
| `Email:From` | Remitente | `noreply@optimeet.com` | No |
| `Email:FromName` | Nombre del remitente | `Optimeet` | No |
| `Email:ApiKey` | API key del proveedor de email (si aplica) | — | **Sí** |
| `Frontend:BaseUrl` | URL base del panel web (links de activación y de reset de empleados y admins) | `http://localhost:5173` | No |
| `Frontend:CoworkingBaseUrl` | URL base de la web pública de coworking (link de reset de los usuarios externos) | `http://localhost:5174` | No |
| `SuperAdmin:Email` | Email del SuperAdmin que se crea al arrancar si no hay ninguno. Ver [SuperAdmin inicial](#superadmin-inicial). | `admin@tudominio.com` | No |
| `SuperAdmin:Password` | Contraseña temporal de ese SuperAdmin (8 a 64 caracteres) | — | **Sí** |
| `SuperAdmin:FullName` | Nombre del SuperAdmin (opcional, por defecto `Super Admin`) | `Equipo Optimeet` | No |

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

A diferencia de `Jwt:Key` (que **generás vos**), `Email:ApiKey` **te la da tu proveedor de email** (SendGrid, Mailgun, Amazon SES, etc.). Se obtiene desde el panel de ese servicio, no se genera localmente. Solo hace falta si vas a enviar emails reales (invitaciones, reset de contraseña); si está vacía, esos envíos quedan deshabilitados pero la app funciona igual. Cargala igual que los demás secretos, por entorno:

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
- Necesita que la tabla `Roles` tenga el rol `SuperAdmin` con `Id = 4` (`RoleType.SuperAdmin`).

---

## Cómo correr el proyecto en local

Asegurate primero de haber configurado `Jwt:Key` (ver [Configuración de secretos](#configuración-de-secretos)). Luego, desde `backend/`:

```powershell
dotnet run --project src/Api
```

La API queda disponible (por defecto) en:

- **HTTP/HTTPS:** según `src/Api/Properties/launchSettings.json`
- **Swagger UI** (solo en entorno `Development`): `/swagger`

**CORS:** está habilitado para `http://localhost:5173` (`admin-front`) y `http://localhost:5174` (`coworking-front`). Si un frontend corre en otro puerto, actualizar la política en [`src/Api/Program.cs`](src/Api/Program.cs).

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
│   └── schema.sql        # Dump de la base (esquema + seed) — método oficial de setup
└── migrations/           # Scripts SQL incrementales (histórico, no necesario para setup)
```
