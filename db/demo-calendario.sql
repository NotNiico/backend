SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM Reservations WHERE CHARINDEX(N'[demo calendario]', Purpose) = 1)
    THROW 50001, 'Los datos de demo ya existen. Borralos antes de volver a cargarlos.', 1;

DECLARE @Org INT = 1;
DECLARE @Admin INT = 2;

DECLARE @Demo TABLE (
    Code INT, UserId INT, Type VARCHAR(10), TargetId INT, Qty INT NULL,
    StartLocal DATETIME2, EndLocal DATETIME2, Status VARCHAR(20), ApprovalStatus VARCHAR(20) NULL, Note NVARCHAR(200));

INSERT INTO @Demo VALUES
( 1, 33, 'Space',    5, NULL, '2026-11-02 09:00', '2026-11-02 10:00', 'Confirmed', NULL,       N'Daily de producto'),
( 2, 34, 'Space',    6, NULL, '2026-11-02 09:00', '2026-11-02 11:00', 'Confirmed', NULL,       N'Planificación del sprint'),
( 3, 35, 'Space',   12, NULL, '2026-11-02 10:00', '2026-11-02 11:00', 'Confirmed', NULL,       N'Llamada con proveedor'),
( 4, 36, 'Space',    1, NULL, '2026-11-02 14:00', '2026-11-02 15:30', 'Pending',   'Pending',  N'Presentación a clientes'),
( 5, 37, 'Space',    9, NULL, '2026-11-02 15:00', '2026-11-02 18:00', 'Confirmed', 'Approved', N'Capacitación de onboarding'),
( 6, 38, 'Space',    3, NULL, '2026-11-03 08:00', '2026-11-03 08:15', 'Confirmed', NULL,       N'Prueba de proyector'),
( 7, 39, 'Space',    3, NULL, '2026-11-03 08:15', '2026-11-03 08:45', 'Confirmed', NULL,       N'Repaso de la demo'),
( 8, 40, 'Space',    4, NULL, '2026-11-03 10:00', '2026-11-03 12:00', 'Pending',   'Pending',  N'Reunión de directorio'),
( 9, 41, 'Space',    7, NULL, '2026-11-03 13:00', '2026-11-03 17:00', 'Confirmed', NULL,       N'Workshop de diseño'),
(10, 42, 'Space',   15, NULL, '2026-11-03 08:00', '2026-11-03 19:00', 'Confirmed', NULL,       N'Jornada completa en escritorio'),
(11, 43, 'Resource', 9,    2, '2026-11-03 10:00', '2026-11-03 12:00', 'Confirmed', NULL,       N'Dos proyectores para la demo'),
(12, 44, 'Space',   14, NULL, '2026-11-04 09:00', '2026-11-04 13:00', 'Pending',   'Pending',  N'Evento interno'),
(13, 45, 'Space',    5, NULL, '2026-11-04 09:00', '2026-11-04 10:00', 'Confirmed', NULL,       N'Revisión semanal'),
(14, 47, 'Space',    6, NULL, '2026-11-04 09:00', '2026-11-04 10:00', 'Confirmed', NULL,       N'Entrevista técnica'),
(15, 48, 'Space',   10, NULL, '2026-11-04 09:00', '2026-11-04 10:00', 'Confirmed', NULL,       N'Entrevista de RR. HH.'),
(16, 49, 'Resource',14,    1, '2026-11-04 11:00', '2026-11-04 13:00', 'Pending',   'Pending',  N'Videollamada con inversores'),
(17, 50, 'Resource', 8,    3, '2026-11-04 14:00', '2026-11-04 16:00', 'Confirmed', 'Approved', N'Tablets para la capacitación'),
(18, 51, 'Space',   13, NULL, '2026-11-05 17:00', '2026-11-05 19:00', 'Confirmed', NULL,       N'Llamadas de cierre'),
(19, 52, 'Space',   11, NULL, '2026-11-05 11:00', '2026-11-05 12:00', 'Confirmed', NULL,       N'Brainstorming'),
(20, 53, 'Resource', 5,    1, '2026-11-05 09:00', '2026-11-05 18:00', 'Pending',   'Pending',  N'Visita a planta'),
(21, 54, 'Resource', 6,    2, '2026-11-05 09:00', '2026-11-05 11:00', 'Pending',   'Pending',  N'Notebooks para auditoría'),
(22, 55, 'Space',    1, NULL, '2026-11-06 10:00', '2026-11-06 12:00', 'Confirmed', 'Approved', N'Town hall'),
(23, 56, 'Space',    5, NULL, '2026-11-06 16:00', '2026-11-06 19:00', 'Confirmed', NULL,       N'Retro del mes'),
(24, 57, 'Space',   17, NULL, '2026-11-06 08:00', '2026-11-06 13:00', 'Confirmed', NULL,       N'Mañana de trabajo'),
(25, 58, 'Space',   15, NULL, '2026-11-07 10:00', '2026-11-07 14:00', 'Confirmed', NULL,       N'Guardia de sábado'),
(26, 60, 'Space',    3, NULL, '2026-11-08 18:00', '2026-11-08 21:00', 'Confirmed', NULL,       N'Ensayo del lanzamiento'),
(27, 61, 'Resource',13,    1, '2026-10-30 09:00', '2026-11-03 18:00', 'Confirmed', NULL,       N'Cámara para home office'),
(28, 62, 'Resource',13,    2, '2026-11-03 09:00', '2026-11-05 18:00', 'Confirmed', NULL,       N'Cámaras para el estudio de grabación'),
(29, 33, 'Resource',13,    1, '2026-11-04 09:00', '2026-11-04 18:00', 'Confirmed', NULL,       N'Cámara para una entrevista'),
(30, 34, 'Resource',13,    1, '2026-11-06 09:00', '2026-11-10 18:00', 'Confirmed', NULL,       N'Cámara para viaje de trabajo'),
(31, 61, 'Space',    8, NULL, '2026-11-02 12:00', '2026-11-02 13:00', 'Cancelled', NULL,       N'Cancelada: no tiene que aparecer'),
(32, 62, 'Space',    4, NULL, '2026-11-03 15:00', '2026-11-03 16:00', 'Rejected',  'Rejected', N'Rechazada: no tiene que aparecer'),
(33, 35, 'Space',    7, NULL, '2026-11-05 10:00', '2026-11-05 11:00', 'Cancelled', 'Cancelled', N'Cancelada con solicitud: no tiene que aparecer');

INSERT INTO Reservations (OrganizationId, UserId, Type, TargetId, Quantity, StartTime, EndTime, Purpose, Status)
SELECT @Org, UserId, Type, TargetId, Qty,
       DATEADD(HOUR, 3, StartLocal), DATEADD(HOUR, 3, EndLocal),
       CONCAT(N'[demo calendario] #', Code, N' ', Note), Status
FROM @Demo;

INSERT INTO Approvals (OrganizationId, ReservationId, ApproverId, Status, Comments, DecidedAt)
SELECT @Org, r.Id,
       CASE WHEN d.ApprovalStatus IN ('Approved', 'Rejected') THEN @Admin END,
       d.ApprovalStatus,
       CASE WHEN d.ApprovalStatus = 'Rejected' THEN N'Ese día la sala queda para el directorio.' END,
       CASE WHEN d.ApprovalStatus IN ('Approved', 'Rejected') THEN SYSUTCDATETIME() END
FROM @Demo d
JOIN Reservations r
  ON r.OrganizationId = @Org AND r.Purpose = CONCAT(N'[demo calendario] #', d.Code, N' ', d.Note)
WHERE d.ApprovalStatus IS NOT NULL;

COMMIT;

SELECT
    (SELECT COUNT(*) FROM Reservations WHERE CHARINDEX(N'[demo calendario]', Purpose) = 1) AS Reservas,
    (SELECT COUNT(*) FROM Approvals a JOIN Reservations r ON r.Id = a.ReservationId
      WHERE CHARINDEX(N'[demo calendario]', r.Purpose) = 1) AS Solicitudes;
