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

## `seed_entrega.sql`

Datos con los que se entrega y se demuestra el sistema, y los que usan los casos de prueba. Va sobre una base recién creada (esquema, migraciones 18, 19, 23, 24, 26 y 27, y roles) y reemplaza a `seed_demo.sql`: no se cargan los dos. Si faltan los roles o alguna migración, o si la base ya tiene organizaciones, corta con un mensaje y no carga nada. Todo entra en una sola transacción.

```powershell
sqlcmd -S localhost -E -C -b -I -f 65001 -d BUSINESS_MANAGEMENT_DB -i db/seed_entrega.sql
```

Al terminar muestra un resumen por organización (plan, estado, cantidades y saldo).

| Organización | Suscripción | Configuración | Qué carga |
|---|---|---|---|
| Apple | Premium activa, Visa 4242, tres facturas pagadas | Check-in y coworking, comisión por defecto (15 %), Av. Corrientes 1234, San Nicolás, **sin cuenta para liquidaciones** | Administrador, dos empleados activos, uno desactivado y uno con la invitación pendiente. Espacios internos: Sala Cupertino, Sala de Directorio, Sala de Capacitación (con aprobación) y Sala Anexo (dada de baja). Coworking: Escritorio Flex ($10.000/h), Auditorio Apple Park ($13.000/h, con aprobación) y Sala Creativa (sin tarifa, así que no se publica). Recursos: Proyector Epson EB-X51 (3, por horas), MacBook Pro 14 (5, por días, de 1 a 14) y Cámara Logitech Brio 4K (1, con aprobación). Unas 30 reservas internas en los últimos 15 días hábiles (con asistencia, ausencias, canceladas, rechazadas y una vencida), seis próximas (dos esperando aprobación) y once ventas de coworking. |
| Microsoft | Premium de cortesía | Solo coworking, comisión 20 %, Juana Manso 555, Puerto Madero, cuenta para liquidaciones cargada | Administrador y un empleado. Escritorio Puerto Madero ($8.000/h, $40.000/día), Sala Azure ($20.000/h) y Sala Redmond (interna). Tres ventas de coworking: una vieja ya liquidada en la liquidación mensual, una reciente que deja $32.000 disponibles para "Liquidar ahora" y una próxima. |
| Cartier | Pro activa, Mastercard 4444 | Check-in y reportes, sin coworking, Av. Alvear 1750, Recoleta | Administrador y un empleado. Salón Alvear, Atelier (con aprobación), Tablet iPad Pro (4) y Cámara Sony Alpha (1, con aprobación). Ocho reservas pasadas y dos próximas (una esperando aprobación). |
| Balenciaga | Lite activa, a mitad del período, Visa 4242 | Sin coworking ni check-in, sin espacios con aprobación | Administrador, un empleado, Showroom, Sala de Diseño y una reserva próxima del empleado. |
| Prada | Lite con el pago atrasado: la renovación de ayer fue rechazada (Visa 0002) | Sin servicios adicionales | Administrador y Sala Milán. |
| Gucci | Demo, la prueba vence en 5 días | Check-in, sin ubicación | Solo el administrador: sirve para recorrer el alta desde cero y la contratación de un plan. |
| Samsung | Lite suspendida por falta de pago | Sin servicios adicionales | Administrador, un empleado y Sala Galaxy. Pueden ver sus datos pero no modificarlos ni reservar. |
| Nokia | Cancelada | Organización desactivada | Solo el administrador. Sirve para reactivarla o eliminarla desde el panel del SuperAdmin. |

Además carga un SuperAdmin y tres clientes de coworking. Los usuarios y contraseñas están en el [README del backend](../README.md#datos-de-la-entrega).

**Ventas de coworking de Apple.** Siete cobradas y pasadas, una cancelada por el cliente con reembolso, una rechazada por la organización con reembolso, una reserva próxima ya pagada y una solicitud pagada que espera aprobación. `cliente1@example.com` tiene exactamente tres: una pasada, la reembolsada y la próxima. Como Apple no tiene cuenta cargada, su saldo se acumula: al cargarla desde "Mi organización", el SuperAdmin puede liquidarlo.

**Catálogo público.** Quedan publicados cuatro espacios: dos de Apple y dos de Microsoft. Dos son escritorios individuales y dos tienen proyector.

**Fechas.** Se calculan al ejecutar el script, en la hora de Argentina y sobre días hábiles: lo pasado ocupa las tres semanas anteriores y lo próximo, la semana siguiente. Si se ejecuta un día hábil antes de las 17:00, agrega además una reserva de Apple para ese mismo día (Sala de Directorio, de 10:00 a 18:00, de employee@apple.com) que sirve para probar el check-in. Como el reporte de ocupación abre en el mes en curso, a principios de mes hay que ampliar el rango para ver las reservas cargadas.

**Los estados avanzan solos.** Los procesos de la API siguen corriendo sobre estos datos: a los 7 días de la factura impaga, Prada pasa a suspendida; cuando termina la prueba, Gucci también; las solicitudes sin resolver vencen cuando pasa su horario. Para una demostración conviene cargar el seed pocos días antes.

**No se puede volver a cargar sobre la misma base.** Los movimientos contables (`LedgerEntries`) son de solo inserción, así que para empezar de nuevo hay que recrear la base.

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
