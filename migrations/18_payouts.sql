-- 18: Liquidaciones simuladas a las empresas
-- PayoutAccounts: la cuenta donde se "transfiere" a cada organización (CBU o CVU). Cambiarla crea una
-- fila nueva y desactiva la anterior, así cada liquidación queda ligada a la cuenta que se usó.
-- Payouts: una fila por liquidación. LedgerEntries.PayoutId liga el asiento 'Payout' con su liquidación.

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.PayoutAccounts', 'U') IS NULL
BEGIN
    CREATE TABLE PayoutAccounts (
        Id              INT IDENTITY(1,1) NOT NULL,
        OrganizationId  INT           NOT NULL,
        AccountNumber   CHAR(22)      NOT NULL,
        Alias           NVARCHAR(20)  NULL,
        HolderName      NVARCHAR(100) NOT NULL,
        HolderTaxId     CHAR(11)      NOT NULL,
        IsActive        BIT           NOT NULL CONSTRAINT DF_PayoutAccounts_IsActive DEFAULT 1,
        CreatedAt       DATETIME2     NOT NULL CONSTRAINT DF_PayoutAccounts_CreatedAt DEFAULT SYSUTCDATETIME(),
        CreatedByUserId INT           NOT NULL,
        DeactivatedAt   DATETIME2     NULL,

        CONSTRAINT PK_PayoutAccounts PRIMARY KEY (Id),

        CONSTRAINT FK_PayoutAccounts_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT FK_PayoutAccounts_Users
            FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id),

        CONSTRAINT CK_PayoutAccounts_AccountNumber CHECK (AccountNumber NOT LIKE '%[^0-9]%'),
        CONSTRAINT CK_PayoutAccounts_HolderTaxId CHECK (HolderTaxId NOT LIKE '%[^0-9]%')
    );

    CREATE UNIQUE INDEX UX_PayoutAccounts_ActivePerOrganization
        ON PayoutAccounts (OrganizationId) WHERE IsActive = 1;

    PRINT 'Tabla PayoutAccounts creada.';
END
ELSE
    PRINT 'Tabla PayoutAccounts ya existia: sin cambios.';
GO

IF OBJECT_ID('dbo.Payouts', 'U') IS NULL
BEGIN
    CREATE TABLE Payouts (
        Id              INT IDENTITY(1,1) NOT NULL,
        OrganizationId  INT           NOT NULL,
        PayoutAccountId INT           NOT NULL,
        Kind            NVARCHAR(10)  NOT NULL,
        PeriodStart     DATETIME2     NOT NULL,
        PeriodEnd       DATETIME2     NOT NULL,
        Amount          DECIMAL(10,2) NOT NULL,
        Currency        NVARCHAR(10)  NOT NULL CONSTRAINT DF_Payouts_Currency DEFAULT 'ARS',
        TransferId      NVARCHAR(30)  NOT NULL,
        CreatedAt       DATETIME2     NOT NULL CONSTRAINT DF_Payouts_CreatedAt DEFAULT SYSUTCDATETIME(),
        CreatedByUserId INT           NULL,

        CONSTRAINT PK_Payouts PRIMARY KEY (Id),

        CONSTRAINT UQ_Payouts_TransferId UNIQUE (TransferId),

        CONSTRAINT FK_Payouts_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT FK_Payouts_PayoutAccounts
            FOREIGN KEY (PayoutAccountId) REFERENCES PayoutAccounts(Id),

        CONSTRAINT FK_Payouts_Users
            FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id),

        CONSTRAINT CK_Payouts_Kind CHECK (Kind IN ('Monthly', 'Manual')),
        CONSTRAINT CK_Payouts_Amount CHECK (Amount > 0),
        CONSTRAINT CK_Payouts_Period CHECK (PeriodStart < PeriodEnd)
    );

    CREATE INDEX IX_Payouts_Organization_CreatedAt ON Payouts (OrganizationId, CreatedAt);
    CREATE UNIQUE INDEX UX_Payouts_MonthlyPerPeriod
        ON Payouts (OrganizationId, PeriodEnd) WHERE Kind = 'Monthly';

    PRINT 'Tabla Payouts creada.';
END
ELSE
    PRINT 'Tabla Payouts ya existia: sin cambios.';
GO

IF COL_LENGTH('dbo.LedgerEntries', 'PayoutId') IS NULL
BEGIN
    ALTER TABLE LedgerEntries ADD PayoutId INT NULL;
    PRINT 'Columna LedgerEntries.PayoutId agregada.';
END
ELSE
    PRINT 'LedgerEntries.PayoutId ya existia: sin cambios.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_LedgerEntries_Payouts')
BEGIN
    ALTER TABLE LedgerEntries ADD CONSTRAINT FK_LedgerEntries_Payouts
        FOREIGN KEY (PayoutId) REFERENCES Payouts(Id);
    PRINT 'Restriccion FK_LedgerEntries_Payouts agregada.';
END
ELSE
    PRINT 'FK_LedgerEntries_Payouts ya existia: sin cambios.';
GO
