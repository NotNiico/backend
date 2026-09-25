-- Fase 0 de coworking-tarifas-y-pagos: tarifas por espacio, hold de pago y tabla de pagos.
-- no hace falta toca Organizations: el horario de apertura ya vive en SpaceBusinessHours (migracion 10).

IF COL_LENGTH('dbo.CoworkingRates', 'Period') IS NOT NULL
BEGIN
    SELECT
        SpaceId,
        MIN(OrganizationId)                            AS OrganizationId,
        MAX(CASE WHEN Period LIKE 'H%' THEN Price END) AS HourlyPrice,
        MAX(CASE WHEN Period LIKE 'D%' THEN Price END) AS DailyPrice
    INTO #RatesPivot
    FROM CoworkingRates
    WHERE IsActive = 1
      AND (Period LIKE 'H%' OR Period LIKE 'D%')
    GROUP BY SpaceId;

    DELETE FROM #RatesPivot WHERE HourlyPrice IS NULL;

    DROP TABLE CoworkingRates;

    CREATE TABLE CoworkingRates (
        Id INT IDENTITY(1,1) NOT NULL,
        OrganizationId INT NOT NULL,
        SpaceId INT NOT NULL,
        HourlyPrice DECIMAL(10,2) NOT NULL,
        DailyPrice DECIMAL(10,2) NULL,
        Currency NVARCHAR(10) NOT NULL CONSTRAINT DF_CoworkingRates_Currency DEFAULT 'ARS',
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_CoworkingRates_UpdatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_CoworkingRates PRIMARY KEY (Id),

        CONSTRAINT UQ_CoworkingRates_Space UNIQUE (SpaceId),

        CONSTRAINT FK_CoworkingRates_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT FK_CoworkingRates_Spaces
            FOREIGN KEY (SpaceId) REFERENCES Spaces(Id) ON DELETE CASCADE,

        CONSTRAINT CK_CoworkingRates_HourlyPrice CHECK (HourlyPrice >= 0),
        CONSTRAINT CK_CoworkingRates_DailyPrice CHECK (DailyPrice IS NULL OR DailyPrice >= 0)
    );

    CREATE INDEX IX_CoworkingRates_OrganizationId ON CoworkingRates(OrganizationId);

    INSERT INTO CoworkingRates (OrganizationId, SpaceId, HourlyPrice, DailyPrice)
    SELECT OrganizationId, SpaceId, HourlyPrice, DailyPrice
    FROM #RatesPivot;

    PRINT CONCAT('CoworkingRates migradas a una fila por espacio: ', @@ROWCOUNT);

    DROP TABLE #RatesPivot;
END
ELSE
    PRINT 'CoworkingRates ya estaba en el formato nuevo: sin cambios.';


IF COL_LENGTH('dbo.Reservations', 'HoldUntil') IS NULL
BEGIN
    ALTER TABLE Reservations ADD HoldUntil DATETIME2 NULL;
    PRINT 'Columna Reservations.HoldUntil agregada.';
END
ELSE
    PRINT 'Columna Reservations.HoldUntil ya existia: sin cambios.';


IF OBJECT_ID('dbo.Payments', 'U') IS NULL
BEGIN
    CREATE TABLE Payments (
        Id INT IDENTITY(1,1) NOT NULL,
        OrganizationId INT NOT NULL,
        ReservationId INT NOT NULL,
        Amount DECIMAL(10,2) NOT NULL,
        Currency NVARCHAR(10) NOT NULL CONSTRAINT DF_Payments_Currency DEFAULT 'ARS',
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Payments_Status DEFAULT 'Pending',
        MpPreferenceId NVARCHAR(100) NULL,
        MpPaymentId NVARCHAR(100) NULL,
        MpStatusDetail NVARCHAR(200) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Payments_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_Payments_UpdatedAt DEFAULT SYSUTCDATETIME(),
        RefundedAt DATETIME2 NULL,

        CONSTRAINT PK_Payments PRIMARY KEY (Id),

        CONSTRAINT UQ_Payments_Reservation UNIQUE (ReservationId),

        CONSTRAINT FK_Payments_Reservations
            FOREIGN KEY (ReservationId) REFERENCES Reservations(Id),

        CONSTRAINT FK_Payments_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT CK_Payments_Status
            CHECK (Status IN ('Pending', 'Approved', 'Rejected', 'Refunded')),

        CONSTRAINT CK_Payments_Amount CHECK (Amount >= 0)
    );

    CREATE INDEX IX_Payments_OrganizationId ON Payments(OrganizationId);

    CREATE UNIQUE INDEX UX_Payments_MpPaymentId
        ON Payments(MpPaymentId) WHERE MpPaymentId IS NOT NULL;

    PRINT 'Tabla Payments creada.';
END
ELSE
    PRINT 'Tabla Payments ya existia: sin cambios.';
