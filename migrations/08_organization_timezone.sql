-- 08: Zona horaria por organización.
-- Hasta ahora había un único App:TimeZone en appsettings, o sea una sola zona para
-- toda la instalación. Eso alcanza mientras todos los clientes estén en Argentina,
-- pero rompe apenas haya dos organizaciones en husos distintos: el "día de hoy" del
-- tablero sería el del servidor, no el del cliente.
--
-- Se guarda el id IANA (ej: America/Argentina/Buenos_Aires), NO el nombre de Windows,
-- porque es el que entienden .NET 8+ en cualquier SO y los dos frontends.

IF COL_LENGTH('Organizations', 'TimeZoneId') IS NULL
BEGIN
    ALTER TABLE Organizations
    ADD TimeZoneId NVARCHAR(64) NOT NULL
        CONSTRAINT DF_Organizations_TimeZoneId DEFAULT 'America/Argentina/Buenos_Aires';

    PRINT 'Columna Organizations.TimeZoneId agregada.';
END
ELSE
    PRINT 'Columna Organizations.TimeZoneId ya existía: sin cambios.';
