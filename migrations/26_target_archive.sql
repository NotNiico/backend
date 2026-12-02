-- 26: Espacios y recursos quitados del panel
-- Un espacio o recurso que tuvo reservas no se puede borrar: el historial lo necesita para mostrar
-- su nombre. Cuando el Administrador lo elimina, se marca con ArchivedAt y deja de mostrarse en el
-- panel. Los que nunca tuvieron reservas se borran de verdad.

IF COL_LENGTH('dbo.Spaces', 'ArchivedAt') IS NULL
BEGIN
    ALTER TABLE Spaces ADD ArchivedAt DATETIME2 NULL;

    PRINT 'Columna Spaces.ArchivedAt creada.';
END
ELSE
    PRINT 'Spaces.ArchivedAt ya existía: sin cambios.';
GO

IF COL_LENGTH('dbo.Resources', 'ArchivedAt') IS NULL
BEGIN
    ALTER TABLE Resources ADD ArchivedAt DATETIME2 NULL;

    PRINT 'Columna Resources.ArchivedAt creada.';
END
ELSE
    PRINT 'Resources.ArchivedAt ya existía: sin cambios.';
GO
