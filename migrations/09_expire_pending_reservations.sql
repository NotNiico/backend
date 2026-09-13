-- Backfill del estado 'Expired': cierra las reservas que quedaron Pending y cuyo horario
-- ya paso. Nadie las aprobo y ya no se pueden aprobar, asi que no tienen que seguir
-- figurando en la cola del administrador.
--
-- A partir de ahora esto lo mantiene al dia ReservationExpirationService (corre cada 10
-- minutos). Esta migracion es solo para las filas que ya estaban en la base.

SET XACT_ABORT ON;
BEGIN TRANSACTION;

UPDATE a
SET a.Status = 'Expired'
FROM Approvals a
INNER JOIN Reservations r ON a.ReservationId = r.Id
WHERE a.Status = 'Pending'
  AND r.Status = 'Pending'
  AND r.EndTime <= SYSUTCDATETIME();

PRINT CONCAT('Aprobaciones expiradas: ', @@ROWCOUNT);

UPDATE Reservations
SET Status = 'Expired'
WHERE Status = 'Pending'
  AND EndTime <= SYSUTCDATETIME();

PRINT CONCAT('Reservas expiradas: ', @@ROWCOUNT);

COMMIT;
