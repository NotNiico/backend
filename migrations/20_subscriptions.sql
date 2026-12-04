-- 20: Planes y suscripciones de las organizaciones
-- Plans: el catálogo (Demo, Lite, Premium) con precio mensual, límites y funcionalidades. Lo edita el SuperAdmin.
-- Subscriptions: una por organización, con su plan, estado y período vigente.
-- SubscriptionEvents: historial de la suscripción (alta, cambios de plan, suspensiones...), solo inserción.
-- Backfill: toda organización existente queda en Premium de cortesía, así nada de lo que hoy funciona cambia.

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.Plans', 'U') IS NULL
BEGIN
    CREATE TABLE Plans (
        Id               INT IDENTITY(1,1) NOT NULL,
        Code             NVARCHAR(20)  NOT NULL,
        Name             NVARCHAR(50)  NOT NULL,
        MonthlyPrice     DECIMAL(10,2) NOT NULL,
        Currency         NVARCHAR(10)  NOT NULL CONSTRAINT DF_Plans_Currency DEFAULT 'ARS',
        MaxSpaces        INT           NULL,
        MaxResources     INT           NULL,
        MaxUsers         INT           NULL,
        CoworkingEnabled BIT           NOT NULL,
        CheckinEnabled   BIT           NOT NULL,
        ReportsEnabled   BIT           NOT NULL,
        TrialDays        INT           NULL,
        SortOrder        INT           NOT NULL,
        IsActive         BIT           NOT NULL CONSTRAINT DF_Plans_IsActive DEFAULT 1,
        UpdatedAt        DATETIME2     NOT NULL CONSTRAINT DF_Plans_UpdatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_Plans PRIMARY KEY (Id),

        CONSTRAINT UQ_Plans_Code UNIQUE (Code),

        CONSTRAINT CK_Plans_MonthlyPrice CHECK (MonthlyPrice >= 0 AND MonthlyPrice = ROUND(MonthlyPrice, 0)),
        CONSTRAINT CK_Plans_Limits CHECK (
            (MaxSpaces IS NULL OR MaxSpaces >= 0) AND
            (MaxResources IS NULL OR MaxResources >= 0) AND
            (MaxUsers IS NULL OR MaxUsers >= 1)),
        CONSTRAINT CK_Plans_TrialDays CHECK (TrialDays IS NULL OR TrialDays BETWEEN 1 AND 365)
    );

    PRINT 'Tabla Plans creada.';
END
ELSE
    PRINT 'Tabla Plans ya existia: sin cambios.';
GO

IF NOT EXISTS (SELECT 1 FROM Plans WHERE Code = 'Demo')
    INSERT INTO Plans (Code, Name, MonthlyPrice, MaxSpaces, MaxResources, MaxUsers,
                       CoworkingEnabled, CheckinEnabled, ReportsEnabled, TrialDays, SortOrder)
    VALUES ('Demo', 'Demo', 0, 3, 3, 10, 1, 1, 1, 30, 1);

IF NOT EXISTS (SELECT 1 FROM Plans WHERE Code = 'Lite')
    INSERT INTO Plans (Code, Name, MonthlyPrice, MaxSpaces, MaxResources, MaxUsers,
                       CoworkingEnabled, CheckinEnabled, ReportsEnabled, TrialDays, SortOrder)
    VALUES ('Lite', 'Lite', 59900, 10, 10, 50, 0, 0, 0, NULL, 2);

IF NOT EXISTS (SELECT 1 FROM Plans WHERE Code = 'Premium')
    INSERT INTO Plans (Code, Name, MonthlyPrice, MaxSpaces, MaxResources, MaxUsers,
                       CoworkingEnabled, CheckinEnabled, ReportsEnabled, TrialDays, SortOrder)
    VALUES ('Premium', 'Premium', 179900, NULL, NULL, NULL, 1, 1, 1, NULL, 3);
GO

IF OBJECT_ID('dbo.Subscriptions', 'U') IS NULL
BEGIN
    CREATE TABLE Subscriptions (
        Id                 INT IDENTITY(1,1) NOT NULL,
        OrganizationId     INT           NOT NULL,
        PlanId             INT           NOT NULL,
        Status             NVARCHAR(20)  NOT NULL,
        CurrentPeriodStart DATETIME2     NOT NULL,
        CurrentPeriodEnd   DATETIME2     NOT NULL,
        TrialEndsAt        DATETIME2     NULL,
        PendingPlanId      INT           NULL,
        CancelAtPeriodEnd  BIT           NOT NULL CONSTRAINT DF_Subscriptions_CancelAtPeriodEnd DEFAULT 0,
        IsComplimentary    BIT           NOT NULL CONSTRAINT DF_Subscriptions_IsComplimentary DEFAULT 0,
        CustomMonthlyPrice DECIMAL(10,2) NULL,
        SuspendedAt        DATETIME2     NULL,
        SuspensionReason   NVARCHAR(20)  NULL,
        CreatedAt          DATETIME2     NOT NULL CONSTRAINT DF_Subscriptions_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt          DATETIME2     NOT NULL CONSTRAINT DF_Subscriptions_UpdatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_Subscriptions PRIMARY KEY (Id),

        CONSTRAINT UQ_Subscriptions_Organization UNIQUE (OrganizationId),

        CONSTRAINT FK_Subscriptions_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT FK_Subscriptions_Plans
            FOREIGN KEY (PlanId) REFERENCES Plans(Id),

        CONSTRAINT FK_Subscriptions_PendingPlan
            FOREIGN KEY (PendingPlanId) REFERENCES Plans(Id),

        CONSTRAINT CK_Subscriptions_Status
            CHECK (Status IN ('Trial', 'Active', 'PastDue', 'Suspended', 'Cancelled')),
        CONSTRAINT CK_Subscriptions_SuspensionReason
            CHECK (SuspensionReason IS NULL OR SuspensionReason IN ('TrialEnded', 'PaymentFailed', 'Manual')),
        CONSTRAINT CK_Subscriptions_Period CHECK (CurrentPeriodStart < CurrentPeriodEnd),
        CONSTRAINT CK_Subscriptions_CustomPrice
            CHECK (CustomMonthlyPrice IS NULL OR (CustomMonthlyPrice >= 0 AND CustomMonthlyPrice = ROUND(CustomMonthlyPrice, 0)))
    );

    CREATE INDEX IX_Subscriptions_Status_PeriodEnd ON Subscriptions (Status, CurrentPeriodEnd);

    PRINT 'Tabla Subscriptions creada.';
END
ELSE
    PRINT 'Tabla Subscriptions ya existia: sin cambios.';
GO

IF OBJECT_ID('dbo.SubscriptionEvents', 'U') IS NULL
BEGIN
    CREATE TABLE SubscriptionEvents (
        Id              INT IDENTITY(1,1) NOT NULL,
        SubscriptionId  INT           NOT NULL,
        Kind            NVARCHAR(30)  NOT NULL,
        FromPlanId      INT           NULL,
        ToPlanId        INT           NULL,
        Note            NVARCHAR(200) NULL,
        CreatedByUserId INT           NULL,
        CreatedAt       DATETIME2     NOT NULL CONSTRAINT DF_SubscriptionEvents_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_SubscriptionEvents PRIMARY KEY (Id),

        CONSTRAINT FK_SubscriptionEvents_Subscriptions
            FOREIGN KEY (SubscriptionId) REFERENCES Subscriptions(Id),

        CONSTRAINT FK_SubscriptionEvents_FromPlan
            FOREIGN KEY (FromPlanId) REFERENCES Plans(Id),

        CONSTRAINT FK_SubscriptionEvents_ToPlan
            FOREIGN KEY (ToPlanId) REFERENCES Plans(Id),

        CONSTRAINT FK_SubscriptionEvents_Users
            FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id),

        CONSTRAINT CK_SubscriptionEvents_Kind CHECK (Kind IN (
            'Created', 'PlanChanged', 'PlanScheduled', 'TrialExtended', 'TrialEndingNotified',
            'Renewed', 'PaymentFailed', 'Suspended', 'Reactivated', 'Cancelled'))
    );

    CREATE INDEX IX_SubscriptionEvents_Subscription_CreatedAt ON SubscriptionEvents (SubscriptionId, CreatedAt);

    PRINT 'Tabla SubscriptionEvents creada.';
END
ELSE
    PRINT 'Tabla SubscriptionEvents ya existia: sin cambios.';
GO

DECLARE @premium INT = (SELECT Id FROM Plans WHERE Code = 'Premium');
DECLARE @now DATETIME2 = SYSUTCDATETIME();

INSERT INTO Subscriptions (OrganizationId, PlanId, Status, CurrentPeriodStart, CurrentPeriodEnd, IsComplimentary)
SELECT o.Id, @premium,
       CASE WHEN o.IsActive = 1 THEN 'Active' ELSE 'Cancelled' END,
       @now, DATEADD(MONTH, 1, @now), 1
FROM Organizations o
WHERE NOT EXISTS (SELECT 1 FROM Subscriptions s WHERE s.OrganizationId = o.Id);

PRINT CONCAT('Organizaciones existentes pasadas a Premium de cortesia: ', @@ROWCOUNT);

INSERT INTO SubscriptionEvents (SubscriptionId, Kind, ToPlanId, Note)
SELECT s.Id, 'Created', s.PlanId, 'Migración 20: cortesía'
FROM Subscriptions s
WHERE NOT EXISTS (SELECT 1 FROM SubscriptionEvents e WHERE e.SubscriptionId = s.Id);
GO
