-- Alinea los RECURSOS con lo que ya tienen los espacios (migraciones 10 y 11), mas el modo de reserva, que es lo unico propio de los recursos.

IF COL_LENGTH('dbo.Resources', 'BookingMode') IS NULL
    ALTER TABLE Resources ADD BookingMode NVARCHAR(20) NOT NULL
        CONSTRAINT DF_Resources_BookingMode DEFAULT 'Hourly';

IF COL_LENGTH('dbo.Resources', 'MinDurationMinutes') IS NULL
    ALTER TABLE Resources ADD MinDurationMinutes INT NOT NULL
        CONSTRAINT DF_Resources_MinDurationMinutes DEFAULT 60;

IF COL_LENGTH('dbo.Resources', 'MaxDurationMinutes') IS NULL
    ALTER TABLE Resources ADD MaxDurationMinutes INT NOT NULL
        CONSTRAINT DF_Resources_MaxDurationMinutes DEFAULT 720;

IF COL_LENGTH('dbo.Resources', 'MinDurationDays') IS NULL
    ALTER TABLE Resources ADD MinDurationDays INT NOT NULL
        CONSTRAINT DF_Resources_MinDurationDays DEFAULT 1;

IF COL_LENGTH('dbo.Resources', 'MaxDurationDays') IS NULL
    ALTER TABLE Resources ADD MaxDurationDays INT NOT NULL
        CONSTRAINT DF_Resources_MaxDurationDays DEFAULT 30;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Resources_BookingMode')
    ALTER TABLE Resources ADD CONSTRAINT CK_Resources_BookingMode
        CHECK (BookingMode IN ('Hourly', 'Daily'));


IF OBJECT_ID('dbo.ResourceBusinessHours', 'U') IS NULL
BEGIN
    CREATE TABLE ResourceBusinessHours (
        Id INT IDENTITY(1,1) NOT NULL,
        ResourceId INT NOT NULL,
        DayOfWeek TINYINT NOT NULL,
        IsOpen BIT NOT NULL,
        OpenTime TIME(0) NOT NULL,
        CloseTime TIME(0) NOT NULL,

        CONSTRAINT PK_ResourceBusinessHours PRIMARY KEY (Id),

        CONSTRAINT FK_ResourceBusinessHours_Resources
            FOREIGN KEY (ResourceId) REFERENCES Resources(Id),

        CONSTRAINT UQ_ResourceBusinessHours_Resource_Day
            UNIQUE (ResourceId, DayOfWeek),

        CONSTRAINT CK_ResourceBusinessHours_DayOfWeek
            CHECK (DayOfWeek BETWEEN 0 AND 6),

        CONSTRAINT CK_ResourceBusinessHours_Range
            CHECK (OpenTime < CloseTime)
    );
END

INSERT INTO ResourceBusinessHours (ResourceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
SELECT r.Id, d.DayOfWeek, d.IsOpen, '09:00', '18:00'
FROM Resources r
CROSS JOIN (VALUES
    (0, 0),  
    (1, 1),  
    (2, 1),  
    (3, 1),  
    (4, 1),  
    (5, 1),  
    (6, 0)   
) AS d(DayOfWeek, IsOpen)
WHERE NOT EXISTS (
    SELECT 1 FROM ResourceBusinessHours bh
    WHERE bh.ResourceId = r.Id AND bh.DayOfWeek = d.DayOfWeek
);

PRINT CONCAT('Filas de horario de recursos insertadas: ', @@ROWCOUNT);
