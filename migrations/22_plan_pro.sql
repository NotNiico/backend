-- 22: Plan Pro, intermedio entre Lite y Premium
-- Más espacios, recursos y usuarios que Lite, con check-in y reportes, sin coworking público.
-- Va entre Lite y Premium en el orden: los planes que estaban desde el lugar 3 bajan uno.

SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM Plans WHERE Code = 'Pro')
BEGIN
    UPDATE Plans SET SortOrder = SortOrder + 1, UpdatedAt = SYSUTCDATETIME() WHERE SortOrder >= 3;

    INSERT INTO Plans (Code, Name, MonthlyPrice, MaxSpaces, MaxResources, MaxUsers,
                       CoworkingEnabled, CheckinEnabled, ReportsEnabled, TrialDays, SortOrder)
    VALUES ('Pro', 'Pro', 109900, 25, 25, 150, 0, 1, 1, NULL, 3);

    PRINT 'Plan Pro creado.';
END
ELSE
    PRINT 'El plan Pro ya existia: sin cambios.';
GO
