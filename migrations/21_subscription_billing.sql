-- 21: Cobro simulado de las suscripciones
-- Subscriptions guarda la tarjeta registrada: marca, últimos 4 dígitos y un token opaco de la pasarela
-- (nunca el número). SubscriptionInvoices: una factura por cada cobro (alta, renovación o subida de
-- plan), con el monto congelado, los intentos y el resultado de la pasarela.

SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.Subscriptions', 'CardToken') IS NULL
BEGIN
    ALTER TABLE Subscriptions ADD
        CardBrand NVARCHAR(20)  NULL,
        CardLast4 CHAR(4)       NULL,
        CardToken NVARCHAR(100) NULL;

    PRINT 'Columnas CardBrand, CardLast4 y CardToken agregadas a Subscriptions.';
END
ELSE
    PRINT 'Subscriptions ya tenia la tarjeta: sin cambios.';
GO

IF OBJECT_ID('dbo.SubscriptionInvoices', 'U') IS NULL
BEGIN
    CREATE TABLE SubscriptionInvoices (
        Id                 INT IDENTITY(1,1) NOT NULL,
        SubscriptionId     INT           NOT NULL,
        OrganizationId     INT           NOT NULL,
        Number             NVARCHAR(30)  NOT NULL,
        PlanId             INT           NOT NULL,
        Kind               NVARCHAR(20)  NOT NULL,
        PeriodStart        DATETIME2     NOT NULL,
        PeriodEnd          DATETIME2     NOT NULL,
        Amount             DECIMAL(10,2) NOT NULL,
        Currency           NVARCHAR(10)  NOT NULL CONSTRAINT DF_SubscriptionInvoices_Currency DEFAULT 'ARS',
        Status             NVARCHAR(20)  NOT NULL,
        Provider           NVARCHAR(20)  NOT NULL CONSTRAINT DF_SubscriptionInvoices_Provider DEFAULT 'Simulated',
        ProviderPaymentId  NVARCHAR(100) NULL,
        StatusDetail       NVARCHAR(50)  NULL,
        CardBrand          NVARCHAR(20)  NULL,
        CardLast4          CHAR(4)       NULL,
        AttemptCount       INT           NOT NULL CONSTRAINT DF_SubscriptionInvoices_AttemptCount DEFAULT 0,
        DueAt              DATETIME2     NOT NULL,
        PaidAt             DATETIME2     NULL,
        PaidOutOfBand      BIT           NOT NULL CONSTRAINT DF_SubscriptionInvoices_PaidOutOfBand DEFAULT 0,
        MarkedPaidByUserId INT           NULL,
        CreatedAt          DATETIME2     NOT NULL CONSTRAINT DF_SubscriptionInvoices_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_SubscriptionInvoices PRIMARY KEY (Id),

        CONSTRAINT UQ_SubscriptionInvoices_Number UNIQUE (Number),

        CONSTRAINT FK_SubscriptionInvoices_Subscriptions
            FOREIGN KEY (SubscriptionId) REFERENCES Subscriptions(Id),

        CONSTRAINT FK_SubscriptionInvoices_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT FK_SubscriptionInvoices_Plans
            FOREIGN KEY (PlanId) REFERENCES Plans(Id),

        CONSTRAINT FK_SubscriptionInvoices_Users
            FOREIGN KEY (MarkedPaidByUserId) REFERENCES Users(Id),

        CONSTRAINT CK_SubscriptionInvoices_Kind CHECK (Kind IN ('Activation', 'Renewal', 'Upgrade')),
        CONSTRAINT CK_SubscriptionInvoices_Status CHECK (Status IN ('Pending', 'Paid', 'Void')),
        CONSTRAINT CK_SubscriptionInvoices_Amount CHECK (Amount >= 0),
        CONSTRAINT CK_SubscriptionInvoices_Period CHECK (PeriodStart < PeriodEnd)
    );

    CREATE INDEX IX_SubscriptionInvoices_Organization_CreatedAt ON SubscriptionInvoices (OrganizationId, CreatedAt);
    CREATE INDEX IX_SubscriptionInvoices_Status_DueAt ON SubscriptionInvoices (Status, DueAt);
    CREATE UNIQUE INDEX UX_SubscriptionInvoices_RenewalPerPeriod
        ON SubscriptionInvoices (SubscriptionId, PeriodStart) WHERE Kind = 'Renewal';
    CREATE UNIQUE INDEX UX_SubscriptionInvoices_OnePendingPerSubscription
        ON SubscriptionInvoices (SubscriptionId) WHERE Status = 'Pending';

    PRINT 'Tabla SubscriptionInvoices creada.';
END
ELSE
    PRINT 'Tabla SubscriptionInvoices ya existia: sin cambios.';
GO
