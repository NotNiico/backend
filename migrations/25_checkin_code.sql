-- 25: El código de check-in deja de llamarse QrToken
-- Optimeet no trabaja con hardware: no hay QR ni lector. El check-in es una confirmación de
-- asistencia que el empleado hace desde la app, y el valor que la identifica es un código.
-- Solo cambia el nombre de la columna; los datos y la restricción de unicidad se conservan.

IF COL_LENGTH('dbo.Checkins', 'QrToken') IS NOT NULL
BEGIN
    EXEC sp_rename 'dbo.Checkins.QrToken', 'Code', 'COLUMN';

    PRINT 'Columna Checkins.QrToken renombrada a Code.';
END
ELSE
    PRINT 'Checkins.QrToken ya no existía: sin cambios.';
GO
