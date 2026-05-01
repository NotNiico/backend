-- Agrega OrganizationId denormalizado a Reservations, Approvals, Checkins y CoworkingRates.
-- Ejecutar una sola vez contra la base de datos Optimeet.

-- ============================================================
-- Reservations
-- ============================================================
ALTER TABLE Reservations ADD OrganizationId INT NULL;
GO

UPDATE r SET r.OrganizationId = u.OrganizationId
FROM Reservations r
INNER JOIN Users u ON r.UserId = u.Id;
GO

ALTER TABLE Reservations ALTER COLUMN OrganizationId INT NOT NULL;
GO

ALTER TABLE Reservations ADD CONSTRAINT FK_Reservations_Organizations
    FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id);
GO

CREATE INDEX IX_Reservations_OrganizationId ON Reservations(OrganizationId);
GO

-- ============================================================
-- Approvals
-- ============================================================
ALTER TABLE Approvals ADD OrganizationId INT NULL;
GO

UPDATE a SET a.OrganizationId = r.OrganizationId
FROM Approvals a
INNER JOIN Reservations r ON a.ReservationId = r.Id;
GO

ALTER TABLE Approvals ALTER COLUMN OrganizationId INT NOT NULL;
GO

ALTER TABLE Approvals ADD CONSTRAINT FK_Approvals_Organizations
    FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id);
GO

CREATE INDEX IX_Approvals_OrganizationId ON Approvals(OrganizationId);
GO

-- ============================================================
-- Checkins
-- ============================================================
ALTER TABLE Checkins ADD OrganizationId INT NULL;
GO

UPDATE c SET c.OrganizationId = r.OrganizationId
FROM Checkins c
INNER JOIN Reservations r ON c.ReservationId = r.Id;
GO

ALTER TABLE Checkins ALTER COLUMN OrganizationId INT NOT NULL;
GO

ALTER TABLE Checkins ADD CONSTRAINT FK_Checkins_Organizations
    FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id);
GO

CREATE INDEX IX_Checkins_OrganizationId ON Checkins(OrganizationId);
GO

-- ============================================================
-- CoworkingRates
-- ============================================================
ALTER TABLE CoworkingRates ADD OrganizationId INT NULL;
GO

UPDATE cr SET cr.OrganizationId = s.OrganizationId
FROM CoworkingRates cr
INNER JOIN Spaces s ON cr.SpaceId = s.Id;
GO

ALTER TABLE CoworkingRates ALTER COLUMN OrganizationId INT NOT NULL;
GO

ALTER TABLE CoworkingRates ADD CONSTRAINT FK_CoworkingRates_Organizations
    FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id);
GO

CREATE INDEX IX_CoworkingRates_OrganizationId ON CoworkingRates(OrganizationId);
GO
