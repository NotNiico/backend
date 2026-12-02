SET NOCOUNT ON;
SET XACT_ABORT ON;

IF (SELECT COUNT(*) FROM dbo.Roles WHERE Id IN (1, 2, 3, 4)) < 4
    THROW 50000, N'Faltan los roles. Ejecutá primero db/seed_roles.sql.', 1;

IF OBJECT_ID('dbo.PayoutNotices', 'U') IS NULL
   OR COL_LENGTH('dbo.Users', 'GoogleSubject') IS NULL
   OR COL_LENGTH('dbo.Organizations', 'ArchivedAt') IS NULL
   OR COL_LENGTH('dbo.Spaces', 'ArchivedAt') IS NULL
    THROW 50001, N'Faltan migraciones. Ejecutá primero las 18, 19, 23, 24, 26 y 27 de migrations/.', 1;

IF EXISTS (SELECT 1 FROM dbo.Organizations)
    THROW 50002, N'La base ya tiene organizaciones. Este script carga los datos de la entrega sobre una base recién creada.', 1;

BEGIN TRANSACTION;

DECLARE @nowUtc datetime2(7) = SYSUTCDATETIME();
DECLARE @localNow datetime2(7) = DATEADD(HOUR, -3, @nowUtc);
DECLARE @today date = CAST(@localNow AS date);
DECLARE @monthStart date = DATEFROMPARTS(YEAR(@today), MONTH(@today), 1);
DECLARE @dueEnd date = CASE
    WHEN @localNow < DATEADD(HOUR, 6, CAST(@monthStart AS datetime2(7))) THEN DATEADD(MONTH, -1, @monthStart)
    ELSE @monthStart END;
DECLARE @dueStart date = DATEADD(MONTH, -1, @dueEnd);
DECLARE @dueEndUtc datetime2(7) = DATEADD(HOUR, 3, CAST(@dueEnd AS datetime2(7)));
DECLARE @dueStartUtc datetime2(7) = DATEADD(HOUR, 3, CAST(@dueStart AS datetime2(7)));

DECLARE @cal TABLE (Day date PRIMARY KEY, Back int NULL, Fwd int NULL);

INSERT INTO @cal (Day, Back)
SELECT x.Day, ROW_NUMBER() OVER (ORDER BY x.Day DESC)
FROM (SELECT TOP 70 DATEADD(DAY, -ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), @today) AS Day FROM sys.all_objects) x
WHERE DATEDIFF(DAY, '19000101', x.Day) % 7 < 5;

INSERT INTO @cal (Day, Fwd)
SELECT x.Day, ROW_NUMBER() OVER (ORDER BY x.Day)
FROM (SELECT TOP 40 DATEADD(DAY, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), @today) AS Day FROM sys.all_objects) x
WHERE DATEDIFF(DAY, '19000101', x.Day) % 7 < 5;

DECLARE @demo int = (SELECT Id FROM dbo.Plans WHERE Code = 'Demo');
DECLARE @lite int = (SELECT Id FROM dbo.Plans WHERE Code = 'Lite');
DECLARE @pro int = (SELECT Id FROM dbo.Plans WHERE Code = 'Pro');
DECLARE @premium int = (SELECT Id FROM dbo.Plans WHERE Code = 'Premium');
DECLARE @litePrice decimal(10, 2) = (SELECT MonthlyPrice FROM dbo.Plans WHERE Id = @lite);
DECLARE @proPrice decimal(10, 2) = (SELECT MonthlyPrice FROM dbo.Plans WHERE Id = @pro);
DECLARE @premiumPrice decimal(10, 2) = (SELECT MonthlyPrice FROM dbo.Plans WHERE Id = @premium);

INSERT INTO dbo.Organizations
    (Name, Type, IsActive, CoworkingPublicEnabled, CheckinEnabled, TimeZoneId,
     Address, Neighborhood, City, Latitude, Longitude, CommissionPercent, CreatedAt)
VALUES
    (N'Apple',      N'Tecnología',   1, 1, 1, 'America/Argentina/Buenos_Aires', N'Av. Corrientes 1234', N'San Nicolás',   N'Buenos Aires', -34.603700, -58.381600, NULL,  DATEADD(MONTH, -3, @nowUtc)),
    (N'Microsoft',  N'Tecnología',   1, 1, 0, 'America/Argentina/Buenos_Aires', N'Juana Manso 555',     N'Puerto Madero', N'Buenos Aires', -34.611800, -58.363600, 20.00, DATEADD(MONTH, -2, @nowUtc)),
    (N'Cartier',    N'Moda y lujo',  1, 0, 1, 'America/Argentina/Buenos_Aires', N'Av. Alvear 1750',     N'Recoleta',      N'Buenos Aires', -34.588600, -58.388000, NULL,  DATEADD(DAY, -20, @nowUtc)),
    (N'Balenciaga', N'Moda y lujo',  1, 0, 0, 'America/Argentina/Buenos_Aires', NULL, NULL, NULL, NULL, NULL, NULL, DATEADD(DAY, -45, @nowUtc)),
    (N'Prada',      N'Moda y lujo',  1, 0, 0, 'America/Argentina/Buenos_Aires', NULL, NULL, NULL, NULL, NULL, NULL, DATEADD(DAY, -32, @nowUtc)),
    (N'Gucci',      N'Moda y lujo',  1, 0, 1, 'America/Argentina/Buenos_Aires', NULL, NULL, NULL, NULL, NULL, NULL, DATEADD(DAY, -25, @nowUtc)),
    (N'Samsung',    N'Tecnología',   1, 0, 0, 'America/Argentina/Buenos_Aires', NULL, NULL, NULL, NULL, NULL, NULL, DATEADD(DAY, -40, @nowUtc)),
    (N'Nokia',      N'Tecnología',   0, 0, 0, 'America/Argentina/Buenos_Aires', NULL, NULL, NULL, NULL, NULL, NULL, DATEADD(DAY, -60, @nowUtc));

DECLARE @apple int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Apple');
DECLARE @microsoft int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Microsoft');
DECLARE @cartier int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Cartier');
DECLARE @balenciaga int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Balenciaga');
DECLARE @prada int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Prada');
DECLARE @gucci int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Gucci');
DECLARE @samsung int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Samsung');
DECLARE @nokia int = (SELECT Id FROM dbo.Organizations WHERE Name = N'Nokia');

DECLARE @superHash nvarchar(255) = N'$2a$11$AjKnNBi9f9z0I11ygSxVX.HOeckAu4vMXkTg3R4RzwOm9ooVwhOv2';
DECLARE @adminHash nvarchar(255) = N'$2a$11$RO8DTxzbIE/GlDCArfXUYuCkR5TwR0XnjWTkIkDajt5BItJj8J1Uq';
DECLARE @employeeHash nvarchar(255) = N'$2a$11$DpZN6otTc3cTfA1qztvS8egy09bdenjbSr2vSG96RLXV/RPozWfgC';
DECLARE @clientHash nvarchar(255) = N'$2a$11$08aevTA8EV41wDDYDwwajeoEvUa.gQ6bPHYeo/pUkaFXHZM3OK6ri';

INSERT INTO dbo.Users (OrganizationId, RoleId, Email, PasswordHash, FullName, IsActive, MustChangePassword, CreatedAt)
SELECT v.OrgId, v.RoleId, v.Email, v.PasswordHash, v.FullName, v.IsActive, 0, DATEADD(DAY, -v.DaysAgo, @nowUtc)
FROM (VALUES
    (NULL,        4, N'superadmin@optimeet.com',  @superHash,    N'Equipo Optimeet',   1, 90),
    (@apple,      1, N'admin@apple.com',          @adminHash,    N'Laura Gómez',       1, 90),
    (@apple,      2, N'employee@apple.com',       @employeeHash, N'Martín Pérez',      1, 88),
    (@apple,      2, N'employee2@apple.com',      @employeeHash, N'Sofía Ruiz',        1, 85),
    (@apple,      2, N'employee3@apple.com',      @employeeHash, N'Diego Torres',      0, 80),
    (@apple,      2, N'employee4@apple.com',      N'',           N'Camila Ortiz',      0, 1),
    (@microsoft,  1, N'admin@microsoft.com',      @adminHash,    N'Pablo Ortiz',       1, 60),
    (@microsoft,  2, N'employee@microsoft.com',   @employeeHash, N'Lucas Moreno',      1, 58),
    (@cartier,    1, N'admin@cartier.com',        @adminHash,    N'Valeria Campos',    1, 20),
    (@cartier,    2, N'employee@cartier.com',     @employeeHash, N'Ignacio Ferrari',   1, 19),
    (@balenciaga, 1, N'admin@balenciaga.com',     @adminHash,    N'Florencia Acosta',  1, 45),
    (@balenciaga, 2, N'employee@balenciaga.com',  @employeeHash, N'Bruno Díaz',        1, 44),
    (@prada,      1, N'admin@prada.com',          @adminHash,    N'Renata Molina',     1, 32),
    (@gucci,      1, N'admin@gucci.com',          @adminHash,    N'Agustina Paz',      1, 25),
    (@samsung,    1, N'admin@samsung.com',        @adminHash,    N'Hernán Vega',       1, 40),
    (@samsung,    2, N'employee@samsung.com',     @employeeHash, N'Emilia Castro',     1, 38),
    (@nokia,      1, N'admin@nokia.com',          @adminHash,    N'Mariana Soto',      1, 60),
    (NULL,        3, N'cliente1@example.com',     @clientHash,   N'Julieta Díaz',      1, 45),
    (NULL,        3, N'cliente2@example.com',     @clientHash,   N'Ramiro Vega',       1, 40),
    (NULL,        3, N'cliente3@example.com',     @clientHash,   N'Carla Benítez',     1, 12)
) AS v (OrgId, RoleId, Email, PasswordHash, FullName, IsActive, DaysAgo);

INSERT INTO dbo.UserTokens (UserId, Purpose, TokenHash, ExpiresAt, CreatedAt)
SELECT u.Id, 'Invitation', CONVERT(char(64), HASHBYTES('SHA2_256', CONCAT('entrega-', u.Email)), 2),
       DATEADD(HOUR, 72, @nowUtc), @nowUtc
FROM dbo.Users u
WHERE u.Email = N'employee4@apple.com';

DECLARE @spaces TABLE (
    OrgId int, Name nvarchar(150), Description nvarchar(500), Type nvarchar(50), Capacity int,
    HasProjector bit, HasSound bit, IsCoworking bit, RequiresApproval bit, IsActive bit,
    MinMinutes int, MaxMinutes int, HourlyPrice decimal(10, 2), DailyPrice decimal(10, 2));

INSERT INTO @spaces VALUES
    (@apple,      N'Sala Cupertino',           N'Sala de reuniones con pantalla y pizarra.',               N'Sala',       6,  1, 0, 0, 0, 1, 30, 240, NULL,  NULL),
    (@apple,      N'Sala de Directorio',       N'Sala para reuniones de dirección.',                       N'Sala',       12, 1, 1, 0, 0, 1, 60, 480, NULL,  NULL),
    (@apple,      N'Sala de Capacitación',     N'Aula con proyector y sonido. Requiere aprobación.',       N'Sala',       20, 1, 1, 0, 1, 1, 60, 480, NULL,  NULL),
    (@apple,      N'Sala Anexo',               N'Sala chica fuera de servicio por reformas.',              N'Sala',       4,  0, 0, 0, 0, 0, 30, 240, NULL,  NULL),
    (@apple,      N'Escritorio Flex',          N'Puesto individual en el espacio abierto, con monitor.',   N'Escritorio', 1,  0, 0, 1, 0, 1, 60, 720, 10000, NULL),
    (@apple,      N'Auditorio Apple Park',     N'Auditorio con escenario, proyector y sonido.',            N'Auditorio',  80, 1, 1, 1, 1, 1, 60, 480, 13000, NULL),
    (@apple,      N'Sala Creativa',            N'Sala luminosa para equipos chicos. Todavía sin tarifa.',  N'Sala',       6,  0, 0, 1, 0, 1, 60, 480, NULL,  NULL),
    (@microsoft,  N'Escritorio Puerto Madero', N'Puesto individual con vista al dique.',                   N'Escritorio', 1,  0, 0, 1, 0, 1, 60, 720, 8000,  40000),
    (@microsoft,  N'Sala Azure',               N'Sala de reuniones con proyector.',                        N'Sala',       10, 1, 0, 1, 0, 1, 60, 480, 20000, NULL),
    (@microsoft,  N'Sala Redmond',             N'Sala interna para el equipo.',                            N'Sala',       6,  0, 0, 0, 0, 1, 60, 480, NULL,  NULL),
    (@cartier,    N'Salón Alvear',             N'Salón principal para reuniones y presentaciones.',        N'Sala',       10, 1, 0, 0, 0, 1, 60, 480, NULL,  NULL),
    (@cartier,    N'Atelier',                  N'Espacio de trabajo de diseño. Requiere aprobación.',      N'Sala',       6,  0, 0, 0, 1, 1, 60, 480, NULL,  NULL),
    (@balenciaga, N'Showroom',                 N'Espacio de exhibición de colecciones.',                   N'Sala',       15, 1, 1, 0, 0, 1, 60, 480, NULL,  NULL),
    (@balenciaga, N'Sala de Diseño',           N'Sala para el equipo de diseño.',                          N'Sala',       6,  0, 0, 0, 0, 1, 60, 480, NULL,  NULL),
    (@prada,      N'Sala Milán',               N'Sala de reuniones.',                                      N'Sala',       8,  1, 0, 0, 0, 1, 60, 480, NULL,  NULL),
    (@samsung,    N'Sala Galaxy',              N'Sala de reuniones.',                                      N'Sala',       8,  1, 0, 0, 0, 1, 60, 480, NULL,  NULL);

INSERT INTO dbo.Spaces
    (OrganizationId, Name, Description, Capacity, Type, HasProjector, HasSound, IsCoworking,
     RequiresApproval, IsActive, MinDurationMinutes, MaxDurationMinutes, CreatedAt)
SELECT s.OrgId, s.Name, s.Description, s.Capacity, s.Type, s.HasProjector, s.HasSound, s.IsCoworking,
       s.RequiresApproval, s.IsActive, s.MinMinutes, s.MaxMinutes, o.CreatedAt
FROM @spaces s
JOIN dbo.Organizations o ON o.Id = s.OrgId;

INSERT INTO dbo.SpaceBusinessHours (SpaceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
SELECT x.Id, d.DayOfWeek, CASE WHEN d.DayOfWeek BETWEEN 1 AND 5 THEN 1 ELSE 0 END, '08:00', '19:00'
FROM dbo.Spaces x
CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6)) AS d (DayOfWeek);

INSERT INTO dbo.CoworkingRates (OrganizationId, SpaceId, HourlyPrice, DailyPrice, Currency, UpdatedAt)
SELECT s.OrgId, x.Id, s.HourlyPrice, s.DailyPrice, 'ARS', @nowUtc
FROM @spaces s
JOIN dbo.Spaces x ON x.OrganizationId = s.OrgId AND x.Name = s.Name
WHERE s.HourlyPrice IS NOT NULL;

DECLARE @resources TABLE (
    OrgId int, Name nvarchar(150), Category nvarchar(50), Description nvarchar(500), Quantity int,
    RequiresApproval bit, BookingMode nvarchar(20), MinMinutes int, MaxMinutes int, MinDays int, MaxDays int);

INSERT INTO @resources VALUES
    (@apple,   N'Proyector Epson EB-X51',  N'Audiovisual', N'Proyector portátil con cable HDMI.',          3, 0, 'Hourly', 30, 240, 1, 30),
    (@apple,   N'MacBook Pro 14',          N'Informática', N'Notebook de préstamo por día.',               5, 0, 'Daily',  60, 720, 1, 14),
    (@apple,   N'Cámara Logitech Brio 4K', N'Audiovisual', N'Cámara para videoconferencias. Requiere aprobación.', 1, 1, 'Hourly', 60, 600, 1, 30),
    (@cartier, N'Tablet iPad Pro',         N'Informática', N'Tablet para presentaciones a clientes.',      4, 0, 'Hourly', 30, 240, 1, 30),
    (@cartier, N'Cámara Sony Alpha',       N'Audiovisual', N'Cámara de fotos de producto. Requiere aprobación.', 1, 1, 'Hourly', 60, 480, 1, 30);

INSERT INTO dbo.Resources
    (OrganizationId, Name, Category, Description, Quantity, RequiresApproval, IsActive, BookingMode,
     MinDurationMinutes, MaxDurationMinutes, MinDurationDays, MaxDurationDays, CreatedAt)
SELECT r.OrgId, r.Name, r.Category, r.Description, r.Quantity, r.RequiresApproval, 1, r.BookingMode,
       r.MinMinutes, r.MaxMinutes, r.MinDays, r.MaxDays, o.CreatedAt
FROM @resources r
JOIN dbo.Organizations o ON o.Id = r.OrgId;

INSERT INTO dbo.ResourceBusinessHours (ResourceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
SELECT x.Id, d.DayOfWeek, CASE WHEN d.DayOfWeek BETWEEN 1 AND 5 THEN 1 ELSE 0 END, '08:00', '19:00'
FROM dbo.Resources x
CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6)) AS d (DayOfWeek);

DECLARE @templates TABLE (
    OrgId int, K int, Email nvarchar(150), Type nvarchar(20), Target nvarchar(150),
    StartHour int, Hours int, Quantity int NULL, Purpose nvarchar(200));

INSERT INTO @templates VALUES
    (@apple,   0, N'employee@apple.com',    'Space',    N'Sala Cupertino',          9,  1, NULL, N'Reunión de equipo'),
    (@apple,   1, N'employee2@apple.com',   'Space',    N'Sala de Capacitación',    10, 2, NULL, N'Capacitación interna'),
    (@apple,   2, N'employee@apple.com',    'Resource', N'Proyector Epson EB-X51',  14, 2, 1,    N'Presentación a clientes'),
    (@apple,   3, N'employee2@apple.com',   'Space',    N'Sala de Directorio',      15, 2, NULL, N'Revisión trimestral'),
    (@apple,   4, N'admin@apple.com',       'Space',    N'Sala Cupertino',          11, 1, NULL, N'Entrevista'),
    (@apple,   5, N'employee2@apple.com',   'Resource', N'Proyector Epson EB-X51',  9,  2, 2,    N'Taller'),
    (@apple,   6, N'employee@apple.com',    'Space',    N'Sala de Capacitación',    15, 3, NULL, N'Demo de producto'),
    (@apple,   7, N'employee@apple.com',    'Resource', N'Cámara Logitech Brio 4K', 11, 1, 1,    N'Videollamada con proveedores'),
    (@cartier, 0, N'employee@cartier.com',  'Space',    N'Salón Alvear',            10, 2, NULL, N'Presentación de colección'),
    (@cartier, 1, N'admin@cartier.com',     'Space',    N'Atelier',                 14, 2, NULL, N'Sesión de diseño'),
    (@cartier, 2, N'employee@cartier.com',  'Resource', N'Tablet iPad Pro',         9,  2, 2,    N'Reunión con clientes');

DECLARE @bookings TABLE (
    Seq int IDENTITY(1, 1) PRIMARY KEY, OrgId int, Email nvarchar(150), Type nvarchar(20), Target nvarchar(150),
    StartUtc datetime2(7), EndUtc datetime2(7), Quantity int NULL, Purpose nvarchar(200), Outcome nvarchar(20));

INSERT INTO @bookings (OrgId, Email, Type, Target, StartUtc, EndUtc, Quantity, Purpose, Outcome)
SELECT t.OrgId, t.Email, t.Type, t.Target,
       DATEADD(HOUR, 3 + t.StartHour, CAST(c.Day AS datetime2(7))),
       DATEADD(HOUR, 3 + t.StartHour + t.Hours, CAST(c.Day AS datetime2(7))),
       t.Quantity, t.Purpose,
       CASE
           WHEN c.Back IN (3, 11) AND t.K % 2 = 0 THEN 'Cancelled'
           WHEN c.Back = 7 AND t.K IN (6, 7) THEN 'Rejected'
           WHEN c.Back = 12 AND t.K = 1 THEN 'Expired'
           WHEN c.Back % 5 = 0 AND t.K % 2 = 1 THEN 'NoShow'
           ELSE 'Checked'
       END
FROM @cal c
JOIN @templates t ON t.OrgId = @apple AND t.K IN ((c.Back * 2) % 8, (c.Back * 2 + 1) % 8)
WHERE c.Back BETWEEN 1 AND 15
ORDER BY c.Day, t.StartHour;

INSERT INTO @bookings (OrgId, Email, Type, Target, StartUtc, EndUtc, Quantity, Purpose, Outcome)
SELECT t.OrgId, t.Email, t.Type, t.Target,
       DATEADD(HOUR, 3 + t.StartHour, CAST(c.Day AS datetime2(7))),
       DATEADD(HOUR, 3 + t.StartHour + t.Hours, CAST(c.Day AS datetime2(7))),
       t.Quantity, t.Purpose,
       CASE WHEN c.Back = 4 THEN 'NoShow' ELSE 'Checked' END
FROM @cal c
JOIN @templates t ON t.OrgId = @cartier AND t.K = c.Back % 3
WHERE c.Back BETWEEN 1 AND 8
ORDER BY c.Day, t.StartHour;

INSERT INTO @bookings (OrgId, Email, Type, Target, StartUtc, EndUtc, Quantity, Purpose, Outcome)
SELECT v.OrgId, v.Email, v.Type, v.Target,
       DATEADD(HOUR, 3 + v.StartHour, CAST(c.Day AS datetime2(7))),
       DATEADD(HOUR, 3 + v.EndHour, CAST(e.Day AS datetime2(7))),
       v.Quantity, v.Purpose, v.Outcome
FROM (VALUES
    (@apple,   N'employee@apple.com',   'Space',    N'Sala Cupertino',          1, 1, 10, 11, NULL, N'Reunión semanal',             'Upcoming'),
    (@apple,   N'employee2@apple.com',  'Resource', N'Proyector Epson EB-X51',  1, 1, 14, 16, 2,    N'Presentación de resultados',  'Upcoming'),
    (@apple,   N'employee@apple.com',   'Space',    N'Sala de Capacitación',    2, 2, 9,  11, NULL, N'Capacitación de ventas',      'Pending'),
    (@apple,   N'employee2@apple.com',  'Resource', N'Cámara Logitech Brio 4K', 3, 3, 10, 12, 1,    N'Webinar',                     'Pending'),
    (@apple,   N'employee@apple.com',   'Resource', N'MacBook Pro 14',          2, 4, 8,  19, 1,    N'Viaje de trabajo',            'Upcoming'),
    (@apple,   N'admin@apple.com',      'Space',    N'Sala de Directorio',      4, 4, 10, 12, NULL, N'Reunión con inversores',      'Upcoming'),
    (@cartier, N'employee@cartier.com', 'Space',    N'Salón Alvear',            1, 1, 11, 13, NULL, N'Reunión con proveedores',     'Upcoming'),
    (@cartier, N'employee@cartier.com', 'Space',    N'Atelier',                 2, 2, 10, 12, NULL, N'Prueba de materiales',        'Pending'),
    (@balenciaga, N'employee@balenciaga.com', 'Space', N'Showroom',               2, 2, 15, 16, NULL, N'Presentación de temporada',   'Upcoming')
) AS v (OrgId, Email, Type, Target, StartFwd, EndFwd, StartHour, EndHour, Quantity, Purpose, Outcome)
JOIN @cal c ON c.Fwd = v.StartFwd
JOIN @cal e ON e.Fwd = v.EndFwd;

IF DATEDIFF(DAY, '19000101', @today) % 7 < 5 AND DATEPART(HOUR, @localNow) < 17
    INSERT INTO @bookings (OrgId, Email, Type, Target, StartUtc, EndUtc, Quantity, Purpose, Outcome)
    VALUES (@apple, N'employee@apple.com', 'Space', N'Sala de Directorio',
            DATEADD(HOUR, 3 + 10, CAST(@today AS datetime2(7))), DATEADD(HOUR, 3 + 18, CAST(@today AS datetime2(7))),
            NULL, N'Jornada de planificación', 'Upcoming');

DECLARE @seq int = 1;
DECLARE @lastBooking int = (SELECT MAX(Seq) FROM @bookings);

WHILE @seq <= @lastBooking
BEGIN
    DECLARE @bOrg int, @bEmail nvarchar(150), @bType nvarchar(20), @bTarget nvarchar(150),
            @bStart datetime2(7), @bEnd datetime2(7), @bQuantity int, @bPurpose nvarchar(200), @bOutcome nvarchar(20);

    SELECT @bOrg = OrgId, @bEmail = Email, @bType = Type, @bTarget = Target, @bStart = StartUtc, @bEnd = EndUtc,
           @bQuantity = Quantity, @bPurpose = Purpose, @bOutcome = Outcome
    FROM @bookings WHERE Seq = @seq;

    DECLARE @bUser int = (SELECT Id FROM dbo.Users WHERE Email = @bEmail);
    DECLARE @bAdmin int = (SELECT TOP 1 Id FROM dbo.Users WHERE OrganizationId = @bOrg AND RoleId = 1 ORDER BY Id);
    DECLARE @bTargetId int, @bNeedsApproval bit;

    IF @bType = 'Space'
        SELECT @bTargetId = Id, @bNeedsApproval = RequiresApproval FROM dbo.Spaces WHERE OrganizationId = @bOrg AND Name = @bTarget;
    ELSE
        SELECT @bTargetId = Id, @bNeedsApproval = RequiresApproval FROM dbo.Resources WHERE OrganizationId = @bOrg AND Name = @bTarget;

    DECLARE @bCreated datetime2(7) = CASE
        WHEN @bOutcome IN ('Upcoming', 'Pending') THEN DATEADD(HOUR, -2, @nowUtc)
        ELSE DATEADD(DAY, -2, @bStart) END;
    DECLARE @bStatus nvarchar(20) = CASE @bOutcome
        WHEN 'Cancelled' THEN 'Cancelled'
        WHEN 'Rejected' THEN 'Rejected'
        WHEN 'Expired' THEN 'Expired'
        WHEN 'Pending' THEN 'Pending'
        ELSE 'Confirmed' END;

    INSERT INTO dbo.Reservations
        (UserId, StartTime, EndTime, Purpose, Status, CreatedAt, OrganizationId, Type, TargetId, Quantity, HoldUntil)
    VALUES (@bUser, @bStart, @bEnd, @bPurpose, @bStatus, @bCreated, @bOrg, @bType, @bTargetId, @bQuantity, NULL);
    DECLARE @bReservation int = SCOPE_IDENTITY();

    IF @bNeedsApproval = 1
        INSERT INTO dbo.Approvals (ReservationId, ApproverId, Status, Comments, DecidedAt, CreatedAt, OrganizationId)
        VALUES (@bReservation,
                CASE WHEN @bOutcome IN ('Pending', 'Expired') THEN NULL ELSE @bAdmin END,
                CASE @bOutcome
                    WHEN 'Pending' THEN 'Pending'
                    WHEN 'Expired' THEN 'Expired'
                    WHEN 'Rejected' THEN 'Rejected'
                    ELSE 'Approved' END,
                CASE WHEN @bOutcome = 'Rejected' THEN N'Ese día hay un evento interno en ese horario.' ELSE NULL END,
                CASE WHEN @bOutcome IN ('Pending', 'Expired') THEN NULL ELSE DATEADD(HOUR, 3, @bCreated) END,
                @bCreated, @bOrg);

    IF @bStatus = 'Confirmed' AND EXISTS (SELECT 1 FROM dbo.Organizations WHERE Id = @bOrg AND CheckinEnabled = 1)
        INSERT INTO dbo.Checkins (ReservationId, Code, CheckedInAt, CreatedAt, OrganizationId)
        VALUES (@bReservation, LOWER(REPLACE(CONVERT(nvarchar(36), NEWID()), '-', '')),
                CASE WHEN @bOutcome = 'Checked' THEN DATEADD(MINUTE, 4, @bStart) ELSE NULL END,
                @bCreated, @bOrg);

    SET @seq += 1;
END;

DECLARE @sales TABLE (
    Seq int IDENTITY(1, 1) PRIMARY KEY, OrgId int, Email nvarchar(150), Space nvarchar(150),
    Day date, StartHour int, Hours int, Kind nvarchar(20), Brand nvarchar(20), Last4 char(4));

INSERT INTO @sales (OrgId, Email, Space, Day, StartHour, Hours, Kind, Brand, Last4)
SELECT v.OrgId, v.Email, v.Space, c.Day, v.StartHour, v.Hours, v.Kind, v.Brand, v.Last4
FROM (VALUES
    (@apple,     N'cliente2@example.com', N'Escritorio Flex',          18, 9,  4, 'Paid',     'Mastercard', '4444'),
    (@apple,     N'cliente3@example.com', N'Auditorio Apple Park',     16, 10, 2, 'Paid',     'Visa',       '1111'),
    (@apple,     N'cliente2@example.com', N'Escritorio Flex',          14, 9,  8, 'Paid',     'Mastercard', '4444'),
    (@apple,     N'cliente3@example.com', N'Escritorio Flex',          10, 13, 3, 'Paid',     'Visa',       '1111'),
    (@apple,     N'cliente2@example.com', N'Auditorio Apple Park',     8,  14, 3, 'Paid',     'Mastercard', '4444'),
    (@apple,     N'cliente3@example.com', N'Auditorio Apple Park',     6,  10, 2, 'Paid',     'Visa',       '1111'),
    (@apple,     N'cliente1@example.com', N'Escritorio Flex',          4,  9,  3, 'Refunded', 'Visa',       '4242'),
    (@apple,     N'cliente2@example.com', N'Auditorio Apple Park',     2,  16, 2, 'Rejected', 'Mastercard', '4444'),
    (@apple,     N'cliente1@example.com', N'Escritorio Flex',          1,  9,  3, 'Paid',     'Visa',       '4242'),
    (@microsoft, N'cliente2@example.com', N'Sala Azure',               25, 11, 2, 'Paid',     'Mastercard', '4444'),
    (@microsoft, N'cliente3@example.com', N'Escritorio Puerto Madero', 2,  9,  5, 'Paid',     'Visa',       '1111')
) AS v (OrgId, Email, Space, Back, StartHour, Hours, Kind, Brand, Last4)
JOIN @cal c ON c.Back = v.Back
ORDER BY c.Day, v.StartHour;

INSERT INTO @sales (OrgId, Email, Space, Day, StartHour, Hours, Kind, Brand, Last4)
SELECT v.OrgId, v.Email, v.Space, c.Day, v.StartHour, v.Hours, v.Kind, v.Brand, v.Last4
FROM (VALUES
    (@apple,     N'cliente1@example.com', N'Escritorio Flex',          3, 9,  3, 'Upcoming', 'Visa',       '4242'),
    (@apple,     N'cliente2@example.com', N'Auditorio Apple Park',     4, 10, 2, 'Request',  'Mastercard', '4444'),
    (@microsoft, N'cliente3@example.com', N'Escritorio Puerto Madero', 2, 10, 3, 'Upcoming', 'Visa',       '1111')
) AS v (OrgId, Email, Space, Fwd, StartHour, Hours, Kind, Brand, Last4)
JOIN @cal c ON c.Fwd = v.Fwd
ORDER BY c.Day, v.StartHour;

SET @seq = 1;
DECLARE @lastSale int = (SELECT MAX(Seq) FROM @sales);

WHILE @seq <= @lastSale
BEGIN
    DECLARE @sOrg int, @sEmail nvarchar(150), @sSpace nvarchar(150), @sDay date, @sStartHour int, @sHours int,
            @sKind nvarchar(20), @sBrand nvarchar(20), @sLast4 char(4);

    SELECT @sOrg = OrgId, @sEmail = Email, @sSpace = Space, @sDay = Day, @sStartHour = StartHour, @sHours = Hours,
           @sKind = Kind, @sBrand = Brand, @sLast4 = Last4
    FROM @sales WHERE Seq = @seq;

    DECLARE @sUser int = (SELECT Id FROM dbo.Users WHERE Email = @sEmail);
    DECLARE @sAdmin int = (SELECT TOP 1 Id FROM dbo.Users WHERE OrganizationId = @sOrg AND RoleId = 1 ORDER BY Id);
    DECLARE @sSpaceId int, @sNeedsApproval bit, @sHourly decimal(10, 2), @sDaily decimal(10, 2);

    SELECT @sSpaceId = x.Id, @sNeedsApproval = x.RequiresApproval, @sHourly = r.HourlyPrice, @sDaily = r.DailyPrice
    FROM dbo.Spaces x
    JOIN dbo.CoworkingRates r ON r.SpaceId = x.Id
    WHERE x.OrganizationId = @sOrg AND x.Name = @sSpace;

    DECLARE @sStart datetime2(7) = DATEADD(HOUR, 3 + @sStartHour, CAST(@sDay AS datetime2(7)));
    DECLARE @sEnd datetime2(7) = DATEADD(HOUR, @sHours, @sStart);
    DECLARE @sPaidAt datetime2(7) = CASE
        WHEN @sKind IN ('Upcoming', 'Request') THEN DATEADD(MINUTE, -90 + @seq, @nowUtc)
        ELSE DATEADD(DAY, -3, @sStart) END;
    DECLARE @sAmount decimal(10, 2) = CASE
        WHEN @sDaily IS NOT NULL AND @sHourly * @sHours > @sDaily THEN @sDaily
        ELSE @sHourly * @sHours END;
    DECLARE @sPercent decimal(5, 2) = COALESCE((SELECT CommissionPercent FROM dbo.Organizations WHERE Id = @sOrg), 15.00);
    DECLARE @sCommission decimal(10, 2) = ROUND(@sAmount * @sPercent / 100, 0);
    DECLARE @sRefunded bit = CASE WHEN @sKind IN ('Refunded', 'Rejected') THEN 1 ELSE 0 END;
    DECLARE @sRefundAt datetime2(7) = DATEADD(DAY, 1, @sPaidAt);
    DECLARE @sCode nvarchar(6) = CONCAT('ENT', RIGHT(CONCAT('000', @seq), 3));

    INSERT INTO dbo.Reservations
        (UserId, StartTime, EndTime, Purpose, Status, CreatedAt, OrganizationId, Type, TargetId, Quantity, HoldUntil)
    VALUES (@sUser, @sStart, @sEnd, NULL,
            CASE @sKind WHEN 'Refunded' THEN 'Cancelled' WHEN 'Rejected' THEN 'Rejected' WHEN 'Request' THEN 'Pending' ELSE 'Confirmed' END,
            @sPaidAt, @sOrg, 'Space', @sSpaceId, NULL, NULL);
    DECLARE @sReservation int = SCOPE_IDENTITY();

    IF @sNeedsApproval = 1
        INSERT INTO dbo.Approvals (ReservationId, ApproverId, Status, Comments, DecidedAt, CreatedAt, OrganizationId)
        VALUES (@sReservation,
                CASE WHEN @sKind = 'Request' THEN NULL ELSE @sAdmin END,
                CASE @sKind WHEN 'Request' THEN 'Pending' WHEN 'Rejected' THEN 'Rejected' ELSE 'Approved' END,
                CASE WHEN @sKind = 'Rejected' THEN N'La sala no está disponible ese día por mantenimiento.' ELSE NULL END,
                CASE WHEN @sKind = 'Request' THEN NULL ELSE DATEADD(HOUR, 4, @sPaidAt) END,
                @sPaidAt, @sOrg);

    INSERT INTO dbo.Payments
        (OrganizationId, ReservationId, Amount, Currency, Status, ProviderPaymentId, StatusDetail,
         CreatedAt, UpdatedAt, RefundedAt, Provider, CardBrand, CardLast4, PaidAt, AttemptCount,
         CommissionPercent, CommissionAmount)
    VALUES (@sOrg, @sReservation, @sAmount, 'ARS',
            CASE WHEN @sRefunded = 1 THEN 'Refunded' ELSE 'Approved' END,
            CONCAT('SIM-', FORMAT(@sPaidAt, 'yyyyMMdd'), '-', @sCode), NULL,
            @sPaidAt, CASE WHEN @sRefunded = 1 THEN @sRefundAt ELSE @sPaidAt END,
            CASE WHEN @sRefunded = 1 THEN @sRefundAt ELSE NULL END,
            'Simulated', @sBrand, @sLast4, @sPaidAt, 1, @sPercent, @sCommission);
    DECLARE @sPayment int = SCOPE_IDENTITY();

    INSERT INTO dbo.LedgerEntries
        (OrganizationId, PaymentId, ReservationId, PayoutId, Account, Kind, Amount, Currency, Description, OccurredAt)
    VALUES
        (@sOrg, @sPayment, @sReservation, NULL, 'Organization', 'Sale', @sAmount - @sCommission, 'ARS',
         CONCAT(N'Cobro de la reserva #', @sReservation), @sPaidAt),
        (@sOrg, @sPayment, @sReservation, NULL, 'Platform', 'Commission', @sCommission, 'ARS',
         CONCAT(N'Comisión de la reserva #', @sReservation), @sPaidAt);

    IF @sRefunded = 1
        INSERT INTO dbo.LedgerEntries
            (OrganizationId, PaymentId, ReservationId, PayoutId, Account, Kind, Amount, Currency, Description, OccurredAt)
        VALUES
            (@sOrg, @sPayment, @sReservation, NULL, 'Organization', 'Refund', -(@sAmount - @sCommission), 'ARS',
             CONCAT(N'Reembolso de la reserva #', @sReservation), @sRefundAt),
            (@sOrg, @sPayment, @sReservation, NULL, 'Platform', 'CommissionReversal', -@sCommission, 'ARS',
             CONCAT(N'Devolución de la comisión de la reserva #', @sReservation), @sRefundAt);

    SET @seq += 1;
END;

DECLARE @microsoftAdmin int = (SELECT Id FROM dbo.Users WHERE Email = N'admin@microsoft.com');

INSERT INTO dbo.PayoutAccounts
    (OrganizationId, AccountNumber, Alias, HolderName, HolderTaxId, IsActive, CreatedAt, CreatedByUserId)
VALUES (@microsoft, '0170099220000067797370', N'microsoft.cobros', N'Microsoft Argentina', '30709876542', 1,
        DATEADD(MONTH, -2, @nowUtc), @microsoftAdmin);
DECLARE @microsoftAccount int = SCOPE_IDENTITY();

DECLARE @payoutAt datetime2(7) = DATEADD(HOUR, 9, CAST(@dueEnd AS datetime2(7)));
DECLARE @recentUtc datetime2(7) = (SELECT DATEADD(HOUR, 3, CAST(Day AS datetime2(7))) FROM @cal WHERE Back = 3);
DECLARE @settledUntil datetime2(7) = CASE WHEN @recentUtc < @dueEndUtc THEN @recentUtc ELSE @dueEndUtc END;
DECLARE @payoutAmount decimal(10, 2) = (
    SELECT COALESCE(SUM(l.Amount), 0)
    FROM dbo.LedgerEntries l
    JOIN dbo.Reservations r ON r.Id = l.ReservationId
    WHERE l.OrganizationId = @microsoft AND l.Account = 'Organization' AND r.StartTime < @settledUntil);

IF @payoutAmount > 0
BEGIN
    DECLARE @monthLabel nvarchar(40) = FORMAT(@dueStart, 'MMMM ''de'' yyyy', 'es-AR');

    INSERT INTO dbo.Payouts
        (OrganizationId, PayoutAccountId, Kind, PeriodStart, PeriodEnd, Amount, Currency, TransferId, CreatedAt, CreatedByUserId)
    VALUES (@microsoft, @microsoftAccount, 'Monthly', @dueStartUtc, @dueEndUtc, @payoutAmount, 'ARS',
            CONCAT('TRF-', FORMAT(@dueEnd, 'yyyyMMdd'), '-ENT001'), @payoutAt, NULL);
    DECLARE @payoutId int = SCOPE_IDENTITY();

    INSERT INTO dbo.LedgerEntries
        (OrganizationId, PaymentId, ReservationId, PayoutId, Account, Kind, Amount, Currency, Description, OccurredAt)
    VALUES (@microsoft, NULL, NULL, @payoutId, 'Organization', 'Payout', -@payoutAmount, 'ARS',
            CONCAT(N'Liquidación de ', @monthLabel), @payoutAt);
END
ELSE
    INSERT INTO dbo.PayoutNotices (OrganizationId, PeriodEnd, Kind) VALUES (@microsoft, @dueEndUtc, 'NothingDue');

INSERT INTO dbo.PayoutNotices (OrganizationId, PeriodEnd, Kind)
VALUES (@apple, @dueEndUtc, 'MissingAccount');

DECLARE @subs TABLE (
    OrgId int, PlanId int, Status nvarchar(20), PeriodStart datetime2(7), TrialEndsAt datetime2(7) NULL,
    IsComplimentary bit, SuspendedAt datetime2(7) NULL, SuspensionReason nvarchar(30) NULL,
    CardBrand nvarchar(20) NULL, CardLast4 char(4) NULL, CreatedAt datetime2(7));

INSERT INTO @subs VALUES
    (@apple,      @premium, 'Active',    DATEADD(DAY, -10, @nowUtc), NULL, 0, NULL, NULL, 'Visa', '4242', DATEADD(MONTH, -3, @nowUtc)),
    (@microsoft,  @premium, 'Active',    DATEADD(DAY, -15, @nowUtc), NULL, 1, NULL, NULL, NULL, NULL, DATEADD(MONTH, -2, @nowUtc)),
    (@cartier,    @pro,     'Active',    DATEADD(DAY, -20, @nowUtc), NULL, 0, NULL, NULL, 'Mastercard', '4444', DATEADD(DAY, -20, @nowUtc)),
    (@balenciaga, @lite,    'Active',    DATEADD(DAY, -15, @nowUtc), NULL, 0, NULL, NULL, 'Visa', '4242', DATEADD(DAY, -45, @nowUtc)),
    (@prada,      @lite,    'PastDue',   DATEADD(DAY, -1, @nowUtc),  NULL, 0, NULL, NULL, 'Visa', '0002', DATEADD(DAY, -32, @nowUtc)),
    (@gucci,      @demo,    'Trial',     DATEADD(DAY, -25, @nowUtc), DATEADD(DAY, 5, @nowUtc), 0, NULL, NULL, NULL, NULL, DATEADD(DAY, -25, @nowUtc)),
    (@samsung,    @lite,    'Suspended', DATEADD(DAY, -9, @nowUtc),  NULL, 0, DATEADD(DAY, -2, @nowUtc), 'PaymentFailed', 'Visa', '0002', DATEADD(DAY, -40, @nowUtc)),
    (@nokia,      @lite,    'Cancelled', DATEADD(DAY, -20, @nowUtc), NULL, 0, NULL, NULL, NULL, NULL, DATEADD(DAY, -60, @nowUtc));

INSERT INTO dbo.Subscriptions
    (OrganizationId, PlanId, Status, CurrentPeriodStart, CurrentPeriodEnd, TrialEndsAt, PendingPlanId,
     CancelAtPeriodEnd, IsComplimentary, CustomMonthlyPrice, SuspendedAt, SuspensionReason, CreatedAt, UpdatedAt,
     CardBrand, CardLast4, CardToken)
SELECT s.OrgId, s.PlanId, s.Status, s.PeriodStart,
       COALESCE(s.TrialEndsAt, DATEADD(MONTH, 1, s.PeriodStart)), s.TrialEndsAt, NULL,
       0, s.IsComplimentary, NULL, s.SuspendedAt, s.SuspensionReason, s.CreatedAt, @nowUtc,
       s.CardBrand, s.CardLast4,
       CASE WHEN s.CardLast4 IS NULL THEN NULL ELSE CONCAT('sim_', s.CardLast4, '_entrega', s.OrgId) END
FROM @subs s;

DECLARE @invoices TABLE (
    OrgId int, PlanId int, Kind nvarchar(20), PeriodStart datetime2(7), Amount decimal(10, 2), Status nvarchar(20),
    Brand nvarchar(20), Last4 char(4), Attempts int, Code char(6));

INSERT INTO @invoices VALUES
    (@apple,      @premium, 'Activation', DATEADD(MONTH, -2, DATEADD(DAY, -10, @nowUtc)), @premiumPrice, 'Paid',    'Visa',       '4242', 1, 'ENTA01'),
    (@apple,      @premium, 'Renewal',    DATEADD(MONTH, -1, DATEADD(DAY, -10, @nowUtc)), @premiumPrice, 'Paid',    'Visa',       '4242', 1, 'ENTA02'),
    (@apple,      @premium, 'Renewal',    DATEADD(DAY, -10, @nowUtc),                     @premiumPrice, 'Paid',    'Visa',       '4242', 1, 'ENTA03'),
    (@cartier,    @pro,     'Activation', DATEADD(DAY, -20, @nowUtc),                     @proPrice,     'Paid',    'Mastercard', '4444', 1, 'ENTC01'),
    (@balenciaga, @lite,    'Activation', DATEADD(MONTH, -1, DATEADD(DAY, -15, @nowUtc)), @litePrice,    'Paid',    'Visa',       '4242', 1, 'ENTB01'),
    (@balenciaga, @lite,    'Renewal',    DATEADD(DAY, -15, @nowUtc),                     @litePrice,    'Paid',    'Visa',       '4242', 1, 'ENTB02'),
    (@prada,      @lite,    'Activation', DATEADD(MONTH, -1, DATEADD(DAY, -1, @nowUtc)),  @litePrice,    'Paid',    'Visa',       '4242', 1, 'ENTP01'),
    (@prada,      @lite,    'Renewal',    DATEADD(DAY, -1, @nowUtc),                      @litePrice,    'Pending', 'Visa',       '0002', 1, 'ENTP02'),
    (@samsung,    @lite,    'Activation', DATEADD(MONTH, -1, DATEADD(DAY, -9, @nowUtc)),  @litePrice,    'Paid',    'Visa',       '4242', 1, 'ENTS01'),
    (@samsung,    @lite,    'Renewal',    DATEADD(DAY, -9, @nowUtc),                      @litePrice,    'Pending', 'Visa',       '0002', 3, 'ENTS02');

INSERT INTO dbo.SubscriptionInvoices
    (SubscriptionId, OrganizationId, Number, PlanId, Kind, PeriodStart, PeriodEnd, Amount, Currency, Status,
     Provider, ProviderPaymentId, StatusDetail, CardBrand, CardLast4, AttemptCount, DueAt, PaidAt, PaidOutOfBand,
     MarkedPaidByUserId, CreatedAt)
SELECT s.Id, i.OrgId, CONCAT('SUB-', FORMAT(i.PeriodStart, 'yyyyMMdd'), '-', i.Code), i.PlanId, i.Kind,
       i.PeriodStart, DATEADD(MONTH, 1, i.PeriodStart), i.Amount, 'ARS', i.Status, 'Simulated',
       CASE WHEN i.Status = 'Paid' THEN CONCAT('SIM-', FORMAT(i.PeriodStart, 'yyyyMMdd'), '-', i.Code) ELSE NULL END,
       CASE WHEN i.Status = 'Pending' THEN N'La tarjeta fue rechazada.' ELSE NULL END,
       i.Brand, i.Last4, i.Attempts, i.PeriodStart,
       CASE WHEN i.Status = 'Paid' THEN i.PeriodStart ELSE NULL END, 0, NULL, i.PeriodStart
FROM @invoices i
JOIN dbo.Subscriptions s ON s.OrganizationId = i.OrgId;

INSERT INTO dbo.SubscriptionEvents (SubscriptionId, Kind, FromPlanId, ToPlanId, Note, CreatedByUserId, CreatedAt)
SELECT s.Id, v.Kind, v.FromPlanId, v.ToPlanId, v.Note, NULL, v.CreatedAt
FROM (VALUES
    (@apple,      'Created',             NULL,  @demo,    N'Registro desde la web',  DATEADD(MONTH, -3, @nowUtc)),
    (@apple,      'PlanChanged',         @demo, @premium, N'Plan contratado',        DATEADD(MONTH, -2, DATEADD(DAY, -10, @nowUtc))),
    (@apple,      'Renewed',             NULL,  @premium, N'Renovación mensual',     DATEADD(MONTH, -1, DATEADD(DAY, -10, @nowUtc))),
    (@apple,      'Renewed',             NULL,  @premium, N'Renovación mensual',     DATEADD(DAY, -10, @nowUtc)),
    (@microsoft,  'Created',             NULL,  @premium, N'Asignado por Optimeet',  DATEADD(MONTH, -2, @nowUtc)),
    (@microsoft,  'PlanChanged',         NULL,  @premium, N'Cortesía',               DATEADD(MONTH, -2, @nowUtc)),
    (@cartier,    'Created',             NULL,  @demo,    N'Registro desde la web',  DATEADD(DAY, -20, @nowUtc)),
    (@cartier,    'PlanChanged',         @demo, @pro,     N'Plan contratado',        DATEADD(DAY, -20, @nowUtc)),
    (@balenciaga, 'Created',             NULL,  @demo,    N'Registro desde la web',  DATEADD(DAY, -45, @nowUtc)),
    (@balenciaga, 'PlanChanged',         @demo, @lite,    N'Plan contratado',        DATEADD(MONTH, -1, DATEADD(DAY, -15, @nowUtc))),
    (@balenciaga, 'Renewed',             NULL,  @lite,    N'Renovación mensual',     DATEADD(DAY, -15, @nowUtc)),
    (@prada,      'Created',             NULL,  @demo,    N'Registro desde la web',  DATEADD(DAY, -32, @nowUtc)),
    (@prada,      'PlanChanged',         @demo, @lite,    N'Plan contratado',        DATEADD(MONTH, -1, DATEADD(DAY, -1, @nowUtc))),
    (@prada,      'PaymentFailed',       NULL,  @lite,    N'Tarjeta rechazada',      DATEADD(DAY, -1, @nowUtc)),
    (@gucci,      'Created',             NULL,  @demo,    N'Registro desde la web',  DATEADD(DAY, -25, @nowUtc)),
    (@gucci,      'TrialEndingNotified', NULL,  @lite,    NULL,                      DATEADD(DAY, -2, @nowUtc)),
    (@samsung,    'Created',             NULL,  @demo,    N'Registro desde la web',  DATEADD(DAY, -40, @nowUtc)),
    (@samsung,    'PlanChanged',         @demo, @lite,    N'Plan contratado',        DATEADD(MONTH, -1, DATEADD(DAY, -9, @nowUtc))),
    (@samsung,    'PaymentFailed',       NULL,  @lite,    N'Tarjeta rechazada',      DATEADD(DAY, -9, @nowUtc)),
    (@samsung,    'Suspended',           NULL,  @lite,    N'Factura impaga',         DATEADD(DAY, -2, @nowUtc)),
    (@nokia,      'Created',             NULL,  @lite,    N'Asignado por Optimeet',  DATEADD(DAY, -60, @nowUtc)),
    (@nokia,      'Cancelled',           @lite, NULL,     N'Organización desactivada', DATEADD(DAY, -5, @nowUtc))
) AS v (OrgId, Kind, FromPlanId, ToPlanId, Note, CreatedAt)
JOIN dbo.Subscriptions s ON s.OrganizationId = v.OrgId;

COMMIT TRANSACTION;

SELECT o.Name AS Organizacion, p.Name AS [Plan], s.Status AS Estado,
       (SELECT COUNT(*) FROM dbo.Users u WHERE u.OrganizationId = o.Id) AS Usuarios,
       (SELECT COUNT(*) FROM dbo.Spaces x WHERE x.OrganizationId = o.Id) AS Espacios,
       (SELECT COUNT(*) FROM dbo.Resources r WHERE r.OrganizationId = o.Id) AS Recursos,
       (SELECT COUNT(*) FROM dbo.Reservations r WHERE r.OrganizationId = o.Id) AS Reservas,
       (SELECT COALESCE(SUM(l.Amount), 0) FROM dbo.LedgerEntries l WHERE l.OrganizationId = o.Id AND l.Account = 'Organization') AS Saldo
FROM dbo.Organizations o
JOIN dbo.Subscriptions s ON s.OrganizationId = o.Id
JOIN dbo.Plans p ON p.Id = s.PlanId
ORDER BY o.Id;
