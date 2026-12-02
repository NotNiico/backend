-- 27: Aviso de período sin saldo para liquidar
-- Cuando en el corte mensual una organización no tiene saldo disponible, queda registrado que ese
-- período ya se procesó. Sin ese registro, el proceso horario volvía a intentar todo el mes y
-- liquidaba como del mes anterior la primera plata que quedara disponible.

IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = 'CK_PayoutNotices_Kind' AND definition NOT LIKE '%NothingDue%')
BEGIN
    ALTER TABLE PayoutNotices DROP CONSTRAINT CK_PayoutNotices_Kind;
    ALTER TABLE PayoutNotices ADD CONSTRAINT CK_PayoutNotices_Kind
        CHECK (Kind IN ('MissingAccount', 'NothingDue'));

    PRINT 'Restricción CK_PayoutNotices_Kind actualizada.';
END
ELSE
    PRINT 'CK_PayoutNotices_Kind ya admitía NothingDue: sin cambios.';
GO
