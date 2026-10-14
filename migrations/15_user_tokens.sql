-- 15: Tokens de un solo uso en su propia tabla
-- Invitación, recuperación de contraseña y (después) cambio de email comparten la misma forma:
-- un token que llega por email, vence y se usa una vez. Antes cada uno sumaba dos columnas a
-- Users y el token se guardaba en texto plano. Ahora se guarda solo el hash SHA-256 (hex en
-- mayúsculas), así una copia de la base no permite usar los enlaces pendientes.

IF OBJECT_ID('dbo.UserTokens', 'U') IS NULL
BEGIN
    CREATE TABLE UserTokens (
        Id         INT IDENTITY(1,1) NOT NULL,
        UserId     INT           NOT NULL,
        Purpose    NVARCHAR(30)  NOT NULL,
        TokenHash  CHAR(64)      NOT NULL,
        NewEmail   NVARCHAR(150) NULL,
        ExpiresAt  DATETIME2     NOT NULL,
        CreatedAt  DATETIME2     NOT NULL CONSTRAINT DF_UserTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
        UsedAt     DATETIME2     NULL,
        CONSTRAINT PK_UserTokens PRIMARY KEY (Id),
        CONSTRAINT FK_UserTokens_Users FOREIGN KEY (UserId) REFERENCES Users(Id),
        CONSTRAINT CK_UserTokens_Purpose CHECK (Purpose IN ('Invitation', 'PasswordReset', 'EmailChange'))
    );

    CREATE UNIQUE INDEX UX_UserTokens_TokenHash ON UserTokens (TokenHash);
    CREATE INDEX IX_UserTokens_UserId_Purpose ON UserTokens (UserId, Purpose);

    PRINT 'Tabla UserTokens creada.';
END
ELSE
    PRINT 'UserTokens ya existía: sin cambios.';
GO

-- Copia los tokens vigentes de Users, ya hasheados, para que los enlaces enviados sigan andando.
IF COL_LENGTH('dbo.Users', 'InvitationToken') IS NOT NULL
BEGIN
    EXEC('
        INSERT INTO UserTokens (UserId, Purpose, TokenHash, ExpiresAt)
        SELECT Id, ''Invitation'',
               CONVERT(CHAR(64), HASHBYTES(''SHA2_256'', CAST(InvitationToken AS VARCHAR(200))), 2),
               COALESCE(InvitationTokenExpiry, SYSUTCDATETIME())
        FROM Users
        WHERE InvitationToken IS NOT NULL;

        INSERT INTO UserTokens (UserId, Purpose, TokenHash, ExpiresAt)
        SELECT Id, ''PasswordReset'',
               CONVERT(CHAR(64), HASHBYTES(''SHA2_256'', CAST(ResetToken AS VARCHAR(200))), 2),
               COALESCE(ResetTokenExpiry, SYSUTCDATETIME())
        FROM Users
        WHERE ResetToken IS NOT NULL;
    ');

    ALTER TABLE Users DROP COLUMN InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry;

    PRINT 'Tokens copiados a UserTokens y columnas quitadas de Users.';
END
ELSE
    PRINT 'Users ya no tenía las columnas de tokens: sin cambios.';
GO
