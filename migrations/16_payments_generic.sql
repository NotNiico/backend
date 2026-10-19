IF COL_LENGTH('dbo.Payments', 'MpPaymentId') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Payments_MpPaymentId' AND object_id = OBJECT_ID('dbo.Payments'))
        DROP INDEX UX_Payments_MpPaymentId ON Payments;

    EXEC sp_rename 'dbo.Payments.MpPaymentId', 'ProviderPaymentId', 'COLUMN';
    EXEC('CREATE UNIQUE INDEX UX_Payments_ProviderPaymentId ON Payments (ProviderPaymentId) WHERE ProviderPaymentId IS NOT NULL;');

    PRINT 'Payments.MpPaymentId renombrada a ProviderPaymentId.';
END
ELSE
    PRINT 'Payments.ProviderPaymentId ya existia: sin cambios.';

IF COL_LENGTH('dbo.Payments', 'MpStatusDetail') IS NOT NULL
BEGIN
    EXEC sp_rename 'dbo.Payments.MpStatusDetail', 'StatusDetail', 'COLUMN';
    PRINT 'Payments.MpStatusDetail renombrada a StatusDetail.';
END
ELSE
    PRINT 'Payments.StatusDetail ya existia: sin cambios.';

IF COL_LENGTH('dbo.Payments', 'MpPreferenceId') IS NOT NULL
BEGIN
    ALTER TABLE Payments DROP COLUMN MpPreferenceId;
    PRINT 'Payments.MpPreferenceId eliminada.';
END
ELSE
    PRINT 'Payments.MpPreferenceId ya no existia: sin cambios.';

IF COL_LENGTH('dbo.Payments', 'Provider') IS NULL
BEGIN
    ALTER TABLE Payments ADD
        Provider     NVARCHAR(20) NOT NULL CONSTRAINT DF_Payments_Provider DEFAULT 'Simulated',
        CardBrand    NVARCHAR(20) NULL,
        CardLast4    CHAR(4)      NULL,
        PaidAt       DATETIME2    NULL,
        AttemptCount INT          NOT NULL CONSTRAINT DF_Payments_AttemptCount DEFAULT 0;

    PRINT 'Columnas Provider, CardBrand, CardLast4, PaidAt y AttemptCount agregadas a Payments.';
END
ELSE
    PRINT 'Payments ya tenia las columnas nuevas: sin cambios.';
GO

EXEC('
    UPDATE Payments
    SET PaidAt = UpdatedAt,
        AttemptCount = CASE WHEN AttemptCount = 0 THEN 1 ELSE AttemptCount END
    WHERE Status IN (''Approved'', ''Refunded'') AND PaidAt IS NULL;
');
PRINT CONCAT('Pagos aprobados sin fecha de pago completados con UpdatedAt: ', @@ROWCOUNT);
GO
