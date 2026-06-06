-- ============================================================
-- Optimeet — Migración v2: Flujos de registros y accesos
-- Ejecutar en orden sobre BUSINESS_MANAGEMENT_DB
-- ============================================================

-- 1. Rol SuperAdmin
INSERT INTO Roles (Name, Description)
VALUES ('SuperAdmin', 'Acceso total al sistema. Solo equipo Optimeet.');

-- 2. CoworkingPublicEnabled en Organizations
ALTER TABLE Organizations
ADD CoworkingPublicEnabled BIT NOT NULL DEFAULT 0;

-- 3. Nuevas columnas en Users
ALTER TABLE Users
ADD InvitationToken       NVARCHAR(200) NULL,
    InvitationTokenExpiry DATETIME      NULL,
    ResetToken            NVARCHAR(200) NULL,
    ResetTokenExpiry      DATETIME      NULL,
    MustChangePassword    BIT           NOT NULL DEFAULT 0;

-- 4. OrganizationId pasa a ser nullable (soporte EmpleadoExterno)
ALTER TABLE Users DROP CONSTRAINT FK_Users_Organizations;

ALTER TABLE Users
ALTER COLUMN OrganizationId INT NULL;
