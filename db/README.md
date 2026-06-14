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
