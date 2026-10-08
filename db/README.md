# db/

Setup de la base de datos a partir de un único dump SQL.

## `schema.sql`

Colocá acá el archivo **`schema.sql`** exportado desde DBeaver (o SSMS). Debe contener:

- **Esquema completo:** `CREATE TABLE`, claves primarias/foráneas, índices.
- **Seed mínimo:** los `Roles` y un usuario `Administrador` de ejemplo para poder loguearse.

> No incluyas datos reales (emails, hashes de cuentas reales) ni secretos en este archivo: se versiona en el repo.

### Cómo aplicarlo

```powershell
sqlcmd -S localhost -d BUSINESS_MANAGEMENT_DB -i db/schema.sql
```

o abriéndolo en DBeaver / SSMS / Azure Data Studio sobre la base `BUSINESS_MANAGEMENT_DB`.

### Cómo regenerarlo desde DBeaver

1. **Esquema:** click derecho en la base/schema → *Generate SQL → DDL*.
2. **Datos seed:** click derecho en las tablas del seed → *Export Data → SQL (INSERT)*, respetando el orden de claves foráneas (`Roles`/`Organizations` antes que `Users`).
3. Unir ambos en `schema.sql`.

Las migraciones de [`../migrations/`](../migrations/) quedan como histórico y ya están reflejadas en este dump.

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
