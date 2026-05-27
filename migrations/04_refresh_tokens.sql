CREATE TABLE RefreshTokens (
    Id         INT           IDENTITY(1,1) PRIMARY KEY,
    UserId     INT           NOT NULL,
    Token      NVARCHAR(200) NOT NULL,
    ExpiresAt  DATETIME2     NOT NULL,
    IsRevoked  BIT           NOT NULL CONSTRAINT DF_RefreshTokens_IsRevoked DEFAULT 0,
    CreatedAt  DATETIME2     NOT NULL CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES Users(Id),
    CONSTRAINT UQ_RefreshTokens_Token UNIQUE (Token)
);

CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens(UserId);
