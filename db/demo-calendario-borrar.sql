SET XACT_ABORT ON;
BEGIN TRANSACTION;

DELETE a
FROM Approvals a
JOIN Reservations r ON r.Id = a.ReservationId
WHERE CHARINDEX(N'[demo calendario]', r.Purpose) = 1;

DELETE FROM Reservations
WHERE CHARINDEX(N'[demo calendario]', Purpose) = 1;

COMMIT;