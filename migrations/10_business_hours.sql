-- Horario de disponibilidad por espacio: que dias y de que hora a que hora se puede
-- reservar cada espacio. Una sala de reuniones puede estar disponible de 9 a 12 y otra
-- de 9 a 17, asi que el horario es del espacio, no de la organizacion.
IF OBJECT_ID('dbo.SpaceBusinessHours', 'U') IS NULL
BEGIN
    CREATE TABLE SpaceBusinessHours (
        Id INT IDENTITY(1,1) NOT NULL,
        SpaceId INT NOT NULL,
        DayOfWeek TINYINT NOT NULL,
        IsOpen BIT NOT NULL,
        OpenTime TIME(0) NOT NULL,
        CloseTime TIME(0) NOT NULL,

        CONSTRAINT PK_SpaceBusinessHours PRIMARY KEY (Id),

        CONSTRAINT FK_SpaceBusinessHours_Spaces
            FOREIGN KEY (SpaceId) REFERENCES Spaces(Id),

        CONSTRAINT UQ_SpaceBusinessHours_Space_Day
            UNIQUE (SpaceId, DayOfWeek),

        CONSTRAINT CK_SpaceBusinessHours_DayOfWeek
            CHECK (DayOfWeek BETWEEN 0 AND 6),

        CONSTRAINT CK_SpaceBusinessHours_Range
            CHECK (OpenTime < CloseTime)
    );
END

INSERT INTO SpaceBusinessHours (SpaceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
SELECT s.Id, d.DayOfWeek, d.IsOpen, '08:00', '19:00'
FROM Spaces s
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
    SELECT 1 FROM SpaceBusinessHours bh
    WHERE bh.SpaceId = s.Id AND bh.DayOfWeek = d.DayOfWeek
);

PRINT CONCAT('Filas de horario insertadas: ', @@ROWCOUNT);
