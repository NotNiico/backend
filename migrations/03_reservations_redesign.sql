-- Rediseño de Reservations: una fila = una cosa reservada (Space O Resource), con tiempos independientes.
-- Reemplaza el modelo viejo (SpaceId nullable + tabla ReservationResources).
-- ATENCIÓN: borra todas las reservas, aprobaciones y checkins existentes (base de prueba).
-- Ejecutar todo el archivo de una vez. No usa GO; corre como un único batch.

-- 1) Limpiar datos dependientes antes de cambiar el schema
DELETE FROM Checkins;
DELETE FROM Approvals;
DELETE FROM ReservationResources;
DELETE FROM Reservations;

-- 2) Drop tabla ReservationResources (ya no se usa)
IF OBJECT_ID('dbo.ReservationResources', 'U') IS NOT NULL
    DROP TABLE dbo.ReservationResources;

-- 3) Drop FK sobre Reservations.SpaceId (la FK fue creada con nombre auto-generado, hay que buscarla)
DECLARE @fkName NVARCHAR(128);

SELECT @fkName = fk.name
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
INNER JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
WHERE fk.parent_object_id = OBJECT_ID('dbo.Reservations')
  AND c.name = 'SpaceId';

IF @fkName IS NOT NULL
    EXEC('ALTER TABLE Reservations DROP CONSTRAINT ' + @fkName);

-- 4) Drop índice sobre SpaceId si existe
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Reservations_SpaceId' AND object_id = OBJECT_ID('dbo.Reservations'))
    DROP INDEX IX_Reservations_SpaceId ON Reservations;

-- 5) Drop columna SpaceId
IF EXISTS (SELECT 1 FROM sys.columns WHERE Name = 'SpaceId' AND Object_ID = OBJECT_ID('dbo.Reservations'))
    ALTER TABLE Reservations DROP COLUMN SpaceId;

-- 6) Agregar nuevas columnas. Los DEFAULT van con nombre explícito para poder dropearlos abajo sin variables.
ALTER TABLE Reservations ADD
    Type NVARCHAR(20) NOT NULL CONSTRAINT DF_Reservations_Type DEFAULT 'Space',
    TargetId INT NOT NULL CONSTRAINT DF_Reservations_TargetId DEFAULT 0,
    Quantity INT NULL;

-- 7) Sacar los DEFAULT (sólo los pusimos para permitir NOT NULL en una tabla preexistente)
ALTER TABLE Reservations DROP CONSTRAINT DF_Reservations_Type;
ALTER TABLE Reservations DROP CONSTRAINT DF_Reservations_TargetId;

-- 8) Constraints de validación
ALTER TABLE Reservations ADD CONSTRAINT CK_Reservations_Type
    CHECK (Type IN ('Space', 'Resource'));

ALTER TABLE Reservations ADD CONSTRAINT CK_Reservations_QuantityByType
    CHECK (
        (Type = 'Space' AND Quantity IS NULL)
        OR (Type = 'Resource' AND Quantity IS NOT NULL AND Quantity > 0)
    );

ALTER TABLE Reservations ADD CONSTRAINT CK_Reservations_TimeRange
    CHECK (StartTime < EndTime);

-- 9) Índice compuesto para búsquedas por tipo + target + tiempo
CREATE INDEX IX_Reservations_Type_TargetId_Time
    ON Reservations (Type, TargetId, StartTime, EndTime)
    INCLUDE (Status, Quantity);
