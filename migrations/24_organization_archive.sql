-- 24: Organizaciones quitadas del panel
-- Una organización con movimientos de dinero no se puede borrar: LedgerEntries es de solo
-- agregar. Cuando el SuperAdmin la elimina, se marca con ArchivedAt y deja de mostrarse en el
-- panel; sus registros se conservan. Las que no tienen movimientos se borran de verdad.

IF COL_LENGTH('dbo.Organizations', 'ArchivedAt') IS NULL
BEGIN
    ALTER TABLE Organizations ADD ArchivedAt DATETIME2 NULL;

    PRINT 'Columna Organizations.ArchivedAt creada.';
END
ELSE
    PRINT 'Organizations.ArchivedAt ya existía: sin cambios.';
GO
