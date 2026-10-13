-- 14: Ubicación de la organización 
-- La dirección es de la organización, no del espacio: un edificio con 3 salas y 10
-- escritorios tiene una sola dirección y un solo pin en el mapa.

IF COL_LENGTH('dbo.Organizations', 'Address') IS NULL
BEGIN
    ALTER TABLE Organizations ADD
        Address      NVARCHAR(200) NULL,
        Neighborhood NVARCHAR(80)  NULL,
        City         NVARCHAR(80)  NULL,
        Latitude     DECIMAL(9,6)  NULL,
        Longitude    DECIMAL(9,6)  NULL;

    PRINT 'Columnas de ubicación agregadas a Organizations.';
END
ELSE
    PRINT 'Organizations ya tenía las columnas de ubicación: sin cambios.';
GO

-- Datos de desarrollo: la organización 1 queda con una dirección real de Palermo para
-- poder probar la búsqueda y los mapas desde el primer día.
UPDATE Organizations
SET Address = 'Av. Santa Fe 3200',
    Neighborhood = 'Palermo',
    City = 'Buenos Aires',
    Latitude = -34.588700,
    Longitude = -58.411600
WHERE Id = 1 AND Address IS NULL;
