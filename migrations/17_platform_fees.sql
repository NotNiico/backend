-- 17: Comisión de la plataforma y libro de movimientos
-- Organizations.CommissionPercent: porcentaje propio de la organización (NULL = usa el de la configuración).
-- Payments.CommissionPercent y CommissionAmount: la comisión se congela cuando el pago se aprueba.
-- LedgerEntries: el estado de cuenta. Cada cobro y cada reembolso escribe sus asientos, con signo,
-- para la cuenta de la organización o la de la plataforma. Los saldos se calculan sumando.
-- Es una tabla ledger append-only (SQL Server 2022+): el motor no deja modificar ni borrar asientos.

SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.Organizations', 'CommissionPercent') IS NULL
BEGIN
    ALTER TABLE Organizations ADD
        CommissionPercent DECIMAL(5,2) NULL
            CONSTRAINT CK_Organizations_CommissionPercent CHECK (CommissionPercent BETWEEN 0 AND 30);

    PRINT 'Columna Organizations.CommissionPercent agregada.';
END
ELSE
    PRINT 'Organizations.CommissionPercent ya existia: sin cambios.';
GO

IF COL_LENGTH('dbo.Payments', 'CommissionAmount') IS NULL
BEGIN
    ALTER TABLE Payments ADD
        CommissionPercent DECIMAL(5,2)  NULL,
        CommissionAmount  DECIMAL(10,2) NULL;

    PRINT 'Columnas CommissionPercent y CommissionAmount agregadas a Payments.';
END
ELSE
    PRINT 'Payments ya tenia las columnas de comision: sin cambios.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Payments_Commission')
BEGIN
    ALTER TABLE Payments ADD CONSTRAINT CK_Payments_Commission
        CHECK (CommissionAmount IS NULL OR (CommissionAmount >= 0 AND CommissionAmount <= Amount));

    PRINT 'Restriccion CK_Payments_Commission agregada.';
END
ELSE
    PRINT 'CK_Payments_Commission ya existia: sin cambios.';
GO

IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID('dbo.LedgerEntries') AND ledger_type = 0)
BEGIN
    DROP TABLE LedgerEntries;
    PRINT 'LedgerEntries era una tabla comun: se borra para recrearla como ledger. Los asientos se regeneran abajo.';
END
GO

IF OBJECT_ID('dbo.LedgerEntries', 'U') IS NULL
BEGIN
    CREATE TABLE LedgerEntries (
        Id             INT IDENTITY(1,1) NOT NULL,
        OrganizationId INT           NOT NULL,
        PaymentId      INT           NULL,
        ReservationId  INT           NULL,
        Account        NVARCHAR(20)  NOT NULL,
        Kind           NVARCHAR(30)  NOT NULL,
        Amount         DECIMAL(10,2) NOT NULL,
        Currency       NVARCHAR(10)  NOT NULL CONSTRAINT DF_LedgerEntries_Currency DEFAULT 'ARS',
        Description    NVARCHAR(200) NULL,
        OccurredAt     DATETIME2     NOT NULL CONSTRAINT DF_LedgerEntries_OccurredAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_LedgerEntries PRIMARY KEY (Id),

        CONSTRAINT FK_LedgerEntries_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT FK_LedgerEntries_Payments
            FOREIGN KEY (PaymentId) REFERENCES Payments(Id),

        CONSTRAINT FK_LedgerEntries_Reservations
            FOREIGN KEY (ReservationId) REFERENCES Reservations(Id),

        CONSTRAINT CK_LedgerEntries_Account
            CHECK (Account IN ('Organization', 'Platform')),

        CONSTRAINT CK_LedgerEntries_Kind
            CHECK (Kind IN ('Sale', 'Commission', 'Refund', 'CommissionReversal', 'Payout'))
    )
    WITH (LEDGER = ON (APPEND_ONLY = ON));

    CREATE INDEX IX_LedgerEntries_Org_OccurredAt ON LedgerEntries (OrganizationId, OccurredAt);
    CREATE INDEX IX_LedgerEntries_Account_OccurredAt ON LedgerEntries (Account, OccurredAt);
    CREATE UNIQUE INDEX UX_LedgerEntries_Payment_Kind
        ON LedgerEntries (PaymentId, Kind) WHERE PaymentId IS NOT NULL;

    PRINT 'Tabla LedgerEntries creada como ledger append-only.';
END
ELSE
    PRINT 'Tabla LedgerEntries ya existia: sin cambios.';
GO

-- Backfill: los pagos ya aprobados o reembolsados reciben la comision por defecto (15 %)
-- y sus asientos, para que la demo arranque con historia.
UPDATE Payments
SET CommissionPercent = 15,
    CommissionAmount = ROUND(Amount * 15 / 100, 0)
WHERE Status IN ('Approved', 'Refunded') AND CommissionAmount IS NULL;
PRINT CONCAT('Pagos con comision completada: ', @@ROWCOUNT);

INSERT INTO LedgerEntries (OrganizationId, PaymentId, ReservationId, Account, Kind, Amount, Currency, Description, OccurredAt)
SELECT p.OrganizationId, p.Id, p.ReservationId, 'Organization', 'Sale',
       p.Amount - p.CommissionAmount, p.Currency,
       CONCAT('Cobro de la reserva #', p.ReservationId), COALESCE(p.PaidAt, p.UpdatedAt)
FROM Payments p
WHERE p.Status IN ('Approved', 'Refunded') AND p.CommissionAmount IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM LedgerEntries l WHERE l.PaymentId = p.Id AND l.Kind = 'Sale');
PRINT CONCAT('Asientos Sale creados: ', @@ROWCOUNT);

INSERT INTO LedgerEntries (OrganizationId, PaymentId, ReservationId, Account, Kind, Amount, Currency, Description, OccurredAt)
SELECT p.OrganizationId, p.Id, p.ReservationId, 'Platform', 'Commission',
       p.CommissionAmount, p.Currency,
       CONCAT('Comision de la reserva #', p.ReservationId), COALESCE(p.PaidAt, p.UpdatedAt)
FROM Payments p
WHERE p.Status IN ('Approved', 'Refunded') AND p.CommissionAmount IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM LedgerEntries l WHERE l.PaymentId = p.Id AND l.Kind = 'Commission');
PRINT CONCAT('Asientos Commission creados: ', @@ROWCOUNT);

INSERT INTO LedgerEntries (OrganizationId, PaymentId, ReservationId, Account, Kind, Amount, Currency, Description, OccurredAt)
SELECT p.OrganizationId, p.Id, p.ReservationId, 'Organization', 'Refund',
       -(p.Amount - p.CommissionAmount), p.Currency,
       CONCAT('Reembolso de la reserva #', p.ReservationId), COALESCE(p.RefundedAt, p.UpdatedAt)
FROM Payments p
WHERE p.Status = 'Refunded' AND p.CommissionAmount IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM LedgerEntries l WHERE l.PaymentId = p.Id AND l.Kind = 'Refund');
PRINT CONCAT('Asientos Refund creados: ', @@ROWCOUNT);

INSERT INTO LedgerEntries (OrganizationId, PaymentId, ReservationId, Account, Kind, Amount, Currency, Description, OccurredAt)
SELECT p.OrganizationId, p.Id, p.ReservationId, 'Platform', 'CommissionReversal',
       -p.CommissionAmount, p.Currency,
       CONCAT('Devolucion de la comision de la reserva #', p.ReservationId), COALESCE(p.RefundedAt, p.UpdatedAt)
FROM Payments p
WHERE p.Status = 'Refunded' AND p.CommissionAmount IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM LedgerEntries l WHERE l.PaymentId = p.Id AND l.Kind = 'CommissionReversal');
PRINT CONCAT('Asientos CommissionReversal creados: ', @@ROWCOUNT);
GO
