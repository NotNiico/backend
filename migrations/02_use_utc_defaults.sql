-- Cambia los DEFAULT de CreatedAt para que usen SYSUTCDATETIME() (UTC)
-- en lugar de GETDATE()/SYSDATETIME() (hora local del servidor).
-- Ejecutar una sola vez.

-- Helper: recibe nombre de tabla + columna, dropea el default existente y crea uno nuevo en UTC.
DECLARE @table NVARCHAR(128);
DECLARE @column NVARCHAR(128) = 'CreatedAt';
DECLARE @constraintName NVARCHAR(128);
DECLARE @sql NVARCHAR(MAX);

DECLARE tables_cursor CURSOR FOR
SELECT name FROM (VALUES
    ('Organizations'),
    ('Users'),
    ('Spaces'),
    ('Resources'),
    ('Reservations'),
    ('Approvals'),
    ('Checkins')
) AS t(name);

OPEN tables_cursor;
FETCH NEXT FROM tables_cursor INTO @table;

WHILE @@FETCH_STATUS = 0
BEGIN
    -- Buscar constraint default existente en table.column
    SET @constraintName = NULL;
    SELECT @constraintName = dc.name
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c
        ON dc.parent_object_id = c.object_id
       AND dc.parent_column_id = c.column_id
    WHERE OBJECT_NAME(dc.parent_object_id) = @table
      AND c.name = @column;

    -- Dropear si existe
    IF @constraintName IS NOT NULL
    BEGIN
        SET @sql = 'ALTER TABLE ' + QUOTENAME(@table) + ' DROP CONSTRAINT ' + QUOTENAME(@constraintName);
        EXEC sp_executesql @sql;
    END

    -- Crear nuevo default UTC
    SET @sql = 'ALTER TABLE ' + QUOTENAME(@table) +
               ' ADD CONSTRAINT ' + QUOTENAME('DF_' + @table + '_CreatedAt') +
               ' DEFAULT SYSUTCDATETIME() FOR ' + QUOTENAME(@column);
    EXEC sp_executesql @sql;

    FETCH NEXT FROM tables_cursor INTO @table;
END

CLOSE tables_cursor;
DEALLOCATE tables_cursor;
GO
