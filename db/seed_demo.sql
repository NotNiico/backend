SET NOCOUNT ON;
SET XACT_ABORT ON;

IF (SELECT COUNT(*) FROM dbo.Roles WHERE Id IN (1, 2, 3, 4)) < 4
    THROW 50000, N'Faltan los roles. Ejecutá primero db/seed_roles.sql.', 1;

IF OBJECT_ID('dbo.PayoutAccounts', 'U') IS NULL
    THROW 50001, N'Faltan las tablas de liquidaciones. Ejecutá primero migrations/18_payouts.sql y migrations/19_payout_notices.sql.', 1;

BEGIN TRANSACTION;

DECLARE @nowUtc datetime2(7) = SYSUTCDATETIME();
DECLARE @localNow datetime2(7) = DATEADD(HOUR, -3, @nowUtc);
DECLARE @today date = CAST(@localNow AS date);
DECLARE @monthStart date = DATEFROMPARTS(YEAR(@today), MONTH(@today), 1);
DECLARE @dueEnd date = CASE
    WHEN @localNow < DATEADD(HOUR, 6, CAST(@monthStart AS datetime2(7))) THEN DATEADD(MONTH, -1, @monthStart)
    ELSE @monthStart END;
DECLARE @dueStart date = DATEADD(MONTH, -1, @dueEnd);

DECLARE @d0 date = DATEADD(DAY, 14, @dueStart);
WHILE DATEDIFF(DAY, '19000101', @d0) % 7 >= 5 SET @d0 = DATEADD(DAY, -1, @d0);
DECLARE @d1 date = DATEADD(DAY, -1, @today);
WHILE DATEDIFF(DAY, '19000101', @d1) % 7 >= 5 SET @d1 = DATEADD(DAY, -1, @d1);
DECLARE @d2 date = DATEADD(DAY, -1, @d1);
WHILE DATEDIFF(DAY, '19000101', @d2) % 7 >= 5 SET @d2 = DATEADD(DAY, -1, @d2);

INSERT INTO dbo.Organizations
    (Name, Type, IsActive, CoworkingPublicEnabled, CheckinEnabled, TimeZoneId,
     Address, Neighborhood, City, Latitude, Longitude, CommissionPercent, CreatedAt)
SELECT v.Name, v.Type, 1, v.Coworking, v.Checkin, 'America/Argentina/Buenos_Aires',
       v.Address, v.Neighborhood, v.City, v.Latitude, v.Longitude, v.Commission, DATEADD(MONTH, -3, @nowUtc)
FROM (VALUES
    (N'Apple', N'Tecnología', 1, 1, N'Av. Corrientes 1234', N'San Nicolás', N'CABA', -34.603700, -58.381600, NULL),
    (N'Microsoft', N'Tecnología', 0, 0, NULL, NULL, NULL, NULL, NULL, NULL),
    (N'Google', N'Tecnología', 1, 0, N'Defensa 1200', N'San Telmo', N'CABA', -34.621100, -58.371900, 20.00)
) AS v (Name, Type, Coworking, Checkin, Address, Neighborhood, City, Latitude, Longitude, Commission)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Organizations o WHERE o.Name = v.Name);

DECLARE @apple int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Apple');
DECLARE @microsoft int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Microsoft');
DECLARE @google int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Google');

INSERT INTO dbo.Users (OrganizationId, RoleId, Email, PasswordHash, FullName, IsActive, MustChangePassword, CreatedAt)
SELECT v.OrgId, v.RoleId, v.Email, v.PasswordHash, v.FullName, v.IsActive, 0, DATEADD(MONTH, -3, @nowUtc)
FROM (VALUES
    (NULL,       4, N'superadmin@optimeet.com', N'$2a$11$AjKnNBi9f9z0I11ygSxVX.HOeckAu4vMXkTg3R4RzwOm9ooVwhOv2', N'Carlos Benítez', 1),
    (@apple,     1, N'admin@empresa1.com',      N'$2a$11$RO8DTxzbIE/GlDCArfXUYuCkR5TwR0XnjWTkIkDajt5BItJj8J1Uq', N'Laura Gómez', 1),
    (@apple,     2, N'employee@empresa1.com',   N'$2a$11$DpZN6otTc3cTfA1qztvS8egy09bdenjbSr2vSG96RLXV/RPozWfgC', N'Martín Pérez', 1),
    (@apple,     2, N'employee2@empresa1.com',  N'$2a$11$eFebUg.P/rK8XiAL9XxLr.KBO4LMrob7UbWDq8t6rOTuKWZlo7bCW', N'Sofía Ruiz', 1),
    (@apple,     2, N'employee3@empresa1.com',  N'$2a$11$fMzoue5JaUwyyR5258Alxeoy9uWhRxlgke5PxVgKOqhijXxl/4eH.', N'Diego Torres', 0),
    (@microsoft, 1, N'admin@empresa2.com',      N'$2a$11$IP4jGsuCUA.Vh.3QRWzV1e/DeUx0sguCAFmHxa35DiboUwha7zrye', N'Pablo Ortiz', 1),
    (@microsoft, 2, N'employee@empresa2.com',   N'$2a$11$pliYpDjSiqL/6Z9NDS32zeG6DJsozt0ZhZtH48uJ291M30tzL6Ojq', N'Lucas Moreno', 1),
    (@google,    1, N'admin@empresa3.com',      N'$2a$11$eT6/nnEdNUywhHC7/XO7XOV9ynbOnj8Vhvorzt/3p9IMcJ9qBQodm', N'Valeria Campos', 1),
    (NULL,       3, N'externo@test.com',        N'$2a$11$08aevTA8EV41wDDYDwwajeoEvUa.gQ6bPHYeo/pUkaFXHZM3OK6ri', N'Julieta Díaz', 1),
    (NULL,       3, N'externo2@test.com',       N'$2a$11$znY8W0HwFv9WmwAmBTNqr.ZJofRYDMjf5jVJ5WdRS/Cl2BZRcZ.Qu', N'Ramiro Vega', 1)
) AS v (OrgId, RoleId, Email, PasswordHash, FullName, IsActive)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Email = v.Email);

DECLARE @spaces TABLE (
    OrgId int, Name nvarchar(150), Type nvarchar(50), Capacity int, HasProjector bit, HasSound bit,
    IsCoworking bit, RequiresApproval bit, MinMinutes int, MaxMinutes int, OpenTime time(0), CloseTime time(0),
    HourlyPrice decimal(10, 2), DailyPrice decimal(10, 2));

INSERT INTO @spaces VALUES
    (@apple,     N'Sala Aconcagua',            N'Sala de reuniones', 8,  1, 0, 0, 0, 30, 240, '08:00', '19:00', NULL, NULL),
    (@apple,     N'Auditorio Lanín',           N'Auditorio',         40, 1, 1, 0, 1, 60, 480, '08:00', '19:00', NULL, NULL),
    (@apple,     N'Puesto Coworking Palermo',  N'Escritorio',        1,  0, 0, 1, 0, 60, 720, '08:00', '19:00', 3000, 18000),
    (@apple,     N'Sala Coworking Corrientes', N'Sala',              6,  1, 0, 1, 1, 60, 480, '08:00', '19:00', 5000, 30000),
    (@apple,     N'Puesto Coworking Belgrano', N'Escritorio',        1,  0, 0, 1, 0, 60, 720, '08:00', '19:00', NULL, NULL),
    (@google,    N'Escritorio San Telmo',      N'Escritorio',        1,  0, 0, 1, 0, 60, 480, '09:00', '18:00', 2500, NULL),
    (@microsoft, N'Sala Microsoft 1',          N'Sala de reuniones', 6,  0, 0, 0, 0, 60, 720, '08:00', '19:00', NULL, NULL);

INSERT INTO dbo.Spaces
    (OrganizationId, Name, Description, Capacity, Type, HasProjector, HasSound, IsCoworking,
     RequiresApproval, IsActive, MinDurationMinutes, MaxDurationMinutes, CreatedAt)
SELECT s.OrgId, s.Name, NULL, s.Capacity, s.Type, s.HasProjector, s.HasSound, s.IsCoworking,
       s.RequiresApproval, 1, s.MinMinutes, s.MaxMinutes, DATEADD(MONTH, -3, @nowUtc)
FROM @spaces s
WHERE NOT EXISTS (SELECT 1 FROM dbo.Spaces x WHERE x.OrganizationId = s.OrgId AND x.Name = s.Name);

INSERT INTO dbo.SpaceBusinessHours (SpaceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
SELECT x.Id, d.DayOfWeek, CASE WHEN d.DayOfWeek BETWEEN 1 AND 5 THEN 1 ELSE 0 END, s.OpenTime, s.CloseTime
FROM @spaces s
JOIN dbo.Spaces x ON x.OrganizationId = s.OrgId AND x.Name = s.Name
CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6)) AS d (DayOfWeek)
WHERE NOT EXISTS (SELECT 1 FROM dbo.SpaceBusinessHours h WHERE h.SpaceId = x.Id);

INSERT INTO dbo.CoworkingRates (OrganizationId, SpaceId, HourlyPrice, DailyPrice, Currency, UpdatedAt)
SELECT s.OrgId, x.Id, s.HourlyPrice, s.DailyPrice, 'ARS', @nowUtc
FROM @spaces s
JOIN dbo.Spaces x ON x.OrganizationId = s.OrgId AND x.Name = s.Name
WHERE s.HourlyPrice IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.CoworkingRates r WHERE r.SpaceId = x.Id);

DECLARE @resources TABLE (
    Name nvarchar(150), Category nvarchar(50), Quantity int, RequiresApproval bit, BookingMode nvarchar(20),
    MinMinutes int, MaxMinutes int, MinDays int, MaxDays int);

INSERT INTO @resources VALUES
    (N'Proyector Epson',       N'Audiovisual', 3, 0, 'Hourly', 30, 240, 1, 30),
    (N'Notebook Lenovo',       N'Informática', 5, 0, 'Daily',  60, 720, 1, 30),
    (N'Cámara Logitech Rally', N'Audiovisual', 1, 1, 'Hourly', 60, 240, 1, 30);

INSERT INTO dbo.Resources
    (OrganizationId, Name, Category, Description, Quantity, RequiresApproval, IsActive, BookingMode,
     MinDurationMinutes, MaxDurationMinutes, MinDurationDays, MaxDurationDays, CreatedAt)
SELECT @apple, r.Name, r.Category, NULL, r.Quantity, r.RequiresApproval, 1, r.BookingMode,
       r.MinMinutes, r.MaxMinutes, r.MinDays, r.MaxDays, DATEADD(MONTH, -3, @nowUtc)
FROM @resources r
WHERE NOT EXISTS (SELECT 1 FROM dbo.Resources x WHERE x.OrganizationId = @apple AND x.Name = r.Name);

INSERT INTO dbo.ResourceBusinessHours (ResourceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
SELECT x.Id, d.DayOfWeek, CASE WHEN d.DayOfWeek BETWEEN 1 AND 5 THEN 1 ELSE 0 END, '08:00', '19:00'
FROM @resources r
JOIN dbo.Resources x ON x.OrganizationId = @apple AND x.Name = r.Name
CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6)) AS d (DayOfWeek)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ResourceBusinessHours h WHERE h.ResourceId = x.Id);

DECLARE @googleAdmin int = (SELECT Id FROM dbo.Users WHERE Email = N'admin@empresa3.com');

IF NOT EXISTS (SELECT 1 FROM dbo.PayoutAccounts WHERE OrganizationId = @google AND IsActive = 1)
    INSERT INTO dbo.PayoutAccounts
        (OrganizationId, AccountNumber, Alias, HolderName, HolderTaxId, IsActive, CreatedAt, CreatedByUserId)
    VALUES
        (@google, '0070999000000987654326', N'google.cobros', N'Google', '30712345671', 1,
         DATEADD(MONTH, -2, @nowUtc), @googleAdmin);

IF NOT EXISTS (SELECT 1 FROM dbo.Payments WHERE OrganizationId = @google)
BEGIN
    DECLARE @desk int = (SELECT Id FROM dbo.Spaces WHERE OrganizationId = @google AND Name = N'Escritorio San Telmo');
    DECLARE @client1 int = (SELECT Id FROM dbo.Users WHERE Email = N'externo@test.com');
    DECLARE @client2 int = (SELECT Id FROM dbo.Users WHERE Email = N'externo2@test.com');
    DECLARE @account int = (SELECT Id FROM dbo.PayoutAccounts WHERE OrganizationId = @google AND IsActive = 1);

    DECLARE @sales TABLE (
        Seq int, UserId int, Day date, StartHour int, Hours int, OperationCode char(6),
        ReservationId int NULL, PaymentId int NULL);

    INSERT INTO @sales (Seq, UserId, Day, StartHour, Hours, OperationCode) VALUES
        (1, @client2, @d0, 10, 4, 'DEMGA2'),
        (2, @client1, @d2, 9,  8, 'DEMGB3'),
        (3, @client2, @d1, 10, 2, 'DEMGC4');

    DECLARE @seq int = 1;
    WHILE @seq <= 3
    BEGIN
        DECLARE @userId int, @day date, @startHour int, @hours int, @code char(6);
        SELECT @userId = UserId, @day = Day, @startHour = StartHour, @hours = Hours, @code = OperationCode
        FROM @sales WHERE Seq = @seq;

        DECLARE @start datetime2(7) = DATEADD(HOUR, 3 + @startHour, CAST(@day AS datetime2(7)));
        DECLARE @end datetime2(7) = DATEADD(HOUR, @hours, @start);
        DECLARE @paidAt datetime2(7) = DATEADD(DAY, -1, @start);
        DECLARE @amount decimal(10, 2) = 2500 * @hours;
        DECLARE @commission decimal(10, 2) = ROUND(@amount * 20 / 100, 0);

        INSERT INTO dbo.Reservations
            (UserId, StartTime, EndTime, Purpose, Status, CreatedAt, OrganizationId, Type, TargetId, Quantity, HoldUntil)
        VALUES (@userId, @start, @end, NULL, 'Confirmed', @paidAt, @google, 'Space', @desk, NULL, NULL);
        DECLARE @reservationId int = SCOPE_IDENTITY();

        INSERT INTO dbo.Payments
            (OrganizationId, ReservationId, Amount, Currency, Status, ProviderPaymentId, StatusDetail,
             CreatedAt, UpdatedAt, RefundedAt, Provider, CardBrand, CardLast4, PaidAt, AttemptCount,
             CommissionPercent, CommissionAmount)
        VALUES (@google, @reservationId, @amount, 'ARS', 'Approved',
                CONCAT('SIM-', FORMAT(@paidAt, 'yyyyMMdd'), '-', @code), NULL,
                @paidAt, @paidAt, NULL, 'Simulated', 'Visa', '4242', @paidAt, 1, 20.00, @commission);
        DECLARE @paymentId int = SCOPE_IDENTITY();

        INSERT INTO dbo.LedgerEntries
            (OrganizationId, PaymentId, ReservationId, PayoutId, Account, Kind, Amount, Currency, Description, OccurredAt)
        VALUES
            (@google, @paymentId, @reservationId, NULL, 'Organization', 'Sale', @amount - @commission, 'ARS',
             CONCAT(N'Cobro de la reserva #', @reservationId), @paidAt),
            (@google, @paymentId, @reservationId, NULL, 'Platform', 'Commission', @commission, 'ARS',
             CONCAT(N'Comisión de la reserva #', @reservationId), @paidAt);

        UPDATE @sales SET ReservationId = @reservationId, PaymentId = @paymentId WHERE Seq = @seq;

        IF @seq = 1
        BEGIN
            DECLARE @payoutAmount decimal(10, 2) = @amount - @commission;
            DECLARE @payoutAt datetime2(7) = DATEADD(HOUR, 9, CAST(@dueEnd AS datetime2(7)));
            DECLARE @monthLabel nvarchar(40) = FORMAT(@dueStart, 'MMMM ''de'' yyyy', 'es-AR');

            INSERT INTO dbo.Payouts
                (OrganizationId, PayoutAccountId, Kind, PeriodStart, PeriodEnd, Amount, Currency, TransferId, CreatedAt, CreatedByUserId)
            VALUES (@google, @account, 'Monthly',
                    DATEADD(HOUR, 3, CAST(@dueStart AS datetime2(7))), DATEADD(HOUR, 3, CAST(@dueEnd AS datetime2(7))),
                    @payoutAmount, 'ARS', CONCAT('TRF-', FORMAT(@dueEnd, 'yyyyMMdd'), '-DEMGGZ'), @payoutAt, NULL);
            DECLARE @payoutId int = SCOPE_IDENTITY();

            INSERT INTO dbo.LedgerEntries
                (OrganizationId, PaymentId, ReservationId, PayoutId, Account, Kind, Amount, Currency, Description, OccurredAt)
            VALUES (@google, NULL, NULL, @payoutId, 'Organization', 'Payout', -@payoutAmount, 'ARS',
                    CONCAT(N'Liquidación de ', @monthLabel), @payoutAt);
        END;

        SET @seq += 1;
    END;
END;

COMMIT TRANSACTION;

SELECT o.Name AS Organizacion,
       (SELECT COUNT(*) FROM dbo.Users u WHERE u.OrganizationId = o.Id) AS Usuarios,
       (SELECT COUNT(*) FROM dbo.Spaces s WHERE s.OrganizationId = o.Id) AS Espacios,
       (SELECT COUNT(*) FROM dbo.Resources r WHERE r.OrganizationId = o.Id) AS Recursos,
       (SELECT COALESCE(SUM(l.Amount), 0) FROM dbo.LedgerEntries l WHERE l.OrganizationId = o.Id AND l.Account = 'Organization') AS Saldo
FROM dbo.Organizations o
WHERE o.Name IN (N'Apple', N'Microsoft', N'Google')
ORDER BY o.Name;
