# db/

Scripts para armar la base de datos desde cero. El orden completo de instalación está en el [README del backend](../README.md#base-de-datos).

## `schema.sql`

Dump del esquema exportado desde DBeaver (o SSMS): `CREATE TABLE`, claves primarias/foráneas, índices y restricciones. **Solo trae los cuatro planes** (Demo, Lite, Pro y Premium), que la API necesita para crear organizaciones.

La base tiene que crearse con la intercalación `Modern_Spanish_CI_AS`, que es la de las columnas del dump; con otra, `seed_demo.sql` falla por conflicto de intercalación.

> No incluyas datos reales (emails, hashes de cuentas reales) ni secretos en este archivo: se versiona en el repo.

El dump todavía no incluye las tablas de liquidaciones ni las columnas del ingreso con Google y de las organizaciones quitadas del panel: después de `schema.sql` hay que ejecutar [`../migrations/18_payouts.sql`](../migrations/18_payouts.sql) [`../migrations/19_payout_notices.sql`](../migrations/19_payout_notices.sql), [`../migrations/23_google_sign_in.sql`](../migrations/23_google_sign_in.sql), [`../migrations/24_organization_archive.sql`](../migrations/24_organization_archive.sql), [`../migrations/26_target_archive.sql`](../migrations/26_target_archive.sql) y [`../migrations/27_payout_notice_nothing_due.sql`](../migrations/27_payout_notice_nothing_due.sql). Las migraciones del 01 al 17 ya están reflejadas en el dump.

### Cómo aplicarlo

```powershell
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i db/schema.sql
```

o abriéndolo en DBeaver / SSMS / Azure Data Studio sobre la base `BUSINESS_MANAGEMENT_DB`.

### Cómo regenerarlo desde DBeaver

1. Click derecho en la base/schema → *Generate SQL → DDL*.
2. Guardar el resultado como `schema.sql`.

Si al regenerarlo ya están aplicadas las migraciones 18, 19, 23, 24, 26 y 27, el dump las incluye y dejan de ser un paso aparte (son idempotentes: si se ejecutan igual, avisan que los cambios ya estaban aplicados). En ese caso, actualizá la sección de base de datos del README del backend.

## `seed_roles.sql`

Carga los cuatro roles con los `Id` que usa el código (`Domain/Enums/RoleType.cs`):

| Id | Rol |
|----|-----|
| 1 | Administrador |
| 2 | Empleado |
| 3 | EmpleadoExterno |
| 4 | SuperAdmin |

Se ejecuta después del esquema y de las migraciones 18, 19, 23, 24, 26 y 27. Es idempotente: no duplica roles si ya existen.

```powershell
sqlcmd -S localhost -E -C -b -I -d BUSINESS_MANAGEMENT_DB -i db/seed_roles.sql
```

## `seed_demo.sql`

Datos de prueba opcionales para desarrollo y para ejecutar los casos de prueba. Necesita los roles y las tablas de liquidaciones; si faltan, corta con un mensaje que indica qué ejecutar antes. Es idempotente: si los datos ya están, no los duplica.

```powershell
sqlcmd -S localhost -E -C -b -I -f 65001 -d BUSINESS_MANAGEMENT_DB -i db/seed_demo.sql
```

El archivo está en UTF-8 y tiene tildes: sin `-f 65001`, sqlcmd las guarda mal.

| Organización | Configuración | Qué carga |
|---|---|---|
| Apple | Check-in y coworking público habilitados, comisión por defecto (15 %), Av. Corrientes 1234, San Nicolás, CABA, sin cuenta para liquidaciones | Administrador, dos empleados activos y uno desactivado. Espacios: Sala Aconcagua, Auditorio Lanín (con aprobación), Puesto Coworking Palermo ($3.000/h, $18.000/día), Sala Coworking Corrientes (con aprobación, $5.000/h, $30.000/día) y Puesto Coworking Belgrano (coworking sin tarifa). Recursos: Proyector Epson (3, por horas), Notebook Lenovo (5, por días) y Cámara Logitech Rally (1, por horas, con aprobación). |
| Microsoft | Sin check-in ni coworking | Administrador, un empleado y Sala Microsoft 1. |
| Google | Coworking público, comisión 20 %, Defensa 1200, San Telmo, CABA, cuenta para liquidaciones cargada | Administrador, Escritorio San Telmo ($2.500/h, de 09:00 a 18:00) y tres reservas de coworking pagadas: una del mes anterior ya liquidada en la liquidación mensual y dos de los últimos días hábiles, que dejan $20.000 disponibles para liquidar. |

El seed no crea las suscripciones de sus organizaciones, y sin suscripción la API responde "La organización no tiene una suscripción.". Después de cargarlo hay que ejecutar [`../migrations/20_subscriptions.sql`](../migrations/20_subscriptions.sql), que les asigna Premium de cortesía a las organizaciones que no tienen una.

Además carga un SuperAdmin y dos clientes de coworking. Los usuarios y contraseñas están en el [README del backend](../README.md#datos-de-prueba-opcional).

Las fechas se calculan al ejecutar el script, en la hora de Argentina: las reservas de Google quedan en los dos días hábiles anteriores y la liquidación, en el último cierre mensual. Así, al arrancar la API, el proceso de liquidación mensual encuentra hecho el cierre del mes y no transfiere los $20.000. Si el script se ejecuta en los primeros días del mes, las dos reservas recientes pueden caer en el mes anterior.

Los movimientos contables (`LedgerEntries`) se guardan en una tabla de solo inserción: una vez cargados no se pueden borrar sin eliminar la tabla. Por eso este seed es para bases de desarrollo o de prueba.

## Datos de prueba del calendario

Para probar el Calendario del panel con todos sus casos, en la organización 1 y la semana del
**2 al 8 de noviembre de 2026**: reservas que se superponen, pendientes con su solicitud,
reservas cortas y largas, préstamos de recursos por días que empiezan antes o terminan después de
la semana, espacios abiertos el fin de semana, y canceladas o rechazadas que no tienen que
aparecer. Todas llevan el motivo `[demo calendario]`.

| Script | Qué hace |
|---|---|
| `demo-calendario.sql` | Carga 33 reservas y 11 solicitudes. Si ya están cargadas, se niega a cargarlas de nuevo. |
| `demo-calendario-borrar.sql` | Borra solo esas reservas y sus solicitudes. |

Dependen de los espacios, recursos y usuarios de la organización 1 de la base de desarrollo (ids
fijos). En otra base hay que ajustar los ids.
