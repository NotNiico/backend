-- 19: Avisos de liquidación ya enviados
-- El proceso mensual avisa a los administradores cuando hay saldo para liquidar y falta la cuenta.
-- Esta tabla recuerda qué aviso se mandó por organización y período, para mandarlo una sola vez
-- aunque el servidor se reinicie.

IF OBJECT_ID('dbo.PayoutNotices', 'U') IS NULL
BEGIN
    CREATE TABLE PayoutNotices (
        Id             INT IDENTITY(1,1) NOT NULL,
        OrganizationId INT          NOT NULL,
        PeriodEnd      DATETIME2    NOT NULL,
        Kind           NVARCHAR(30) NOT NULL,
        SentAt         DATETIME2    NOT NULL CONSTRAINT DF_PayoutNotices_SentAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_PayoutNotices PRIMARY KEY (Id),

        CONSTRAINT UQ_PayoutNotices_Organization_Period_Kind UNIQUE (OrganizationId, PeriodEnd, Kind),

        CONSTRAINT FK_PayoutNotices_Organizations
            FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id),

        CONSTRAINT CK_PayoutNotices_Kind CHECK (Kind IN ('MissingAccount'))
    );

    PRINT 'Tabla PayoutNotices creada.';
END
ELSE
    PRINT 'Tabla PayoutNotices ya existia: sin cambios.';
GO
