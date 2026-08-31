-- 07: Imágenes de espacios y recursos.
-- Los espacios tienen galería (varias imágenes ordenadas); los recursos una sola.
-- Se guarda la ruta RELATIVA (ej: /uploads/spaces/5/abc.jpg); la API arma la URL
-- absoluta con el host del request, porque la misma API se consume desde varios
-- hosts a la vez (panel web por localhost, mobile por la IP de red) y en producción
-- por un dominio con HTTPS.
--
-- no hace commit: revisá el resultado y confirmá manualmente.
-- mientras la transacción esté abierta mantiene bloqueos de esquema sobre
-- Spaces y Resources. Si la API está corriendo, conviene pararla o confirmar rápido.

SET XACT_ABORT ON;

BEGIN TRANSACTION;

BEGIN TRY

    -- 1. Clave candidata (Id, OrganizationId) en Spaces.
    -- Necesaria para que SpaceImages pueda referenciar el par y así garantizar que
    -- el OrganizationId de una imagen nunca pueda divergir del de su espacio.
    IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_Spaces_Id_Organization')
    BEGIN
        ALTER TABLE Spaces
        ADD CONSTRAINT UQ_Spaces_Id_Organization UNIQUE (Id, OrganizationId);

        PRINT 'Constraint UQ_Spaces_Id_Organization creada.';
    END
    ELSE
        PRINT 'Constraint UQ_Spaces_Id_Organization ya existía: sin cambios.';

    -- 2. Galería de imágenes de espacios.
    IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'SpaceImages')
    BEGIN
        CREATE TABLE SpaceImages (
            Id             INT IDENTITY(1,1) NOT NULL,
            OrganizationId INT NOT NULL,
            SpaceId        INT NOT NULL,
            Url            NVARCHAR(300) NOT NULL,
            SortOrder      INT NOT NULL CONSTRAINT DF_SpaceImages_SortOrder DEFAULT 0,
            CreatedAt      DATETIME2 NOT NULL CONSTRAINT DF_SpaceImages_CreatedAt DEFAULT SYSUTCDATETIME(),
            CONSTRAINT PK_SpaceImages PRIMARY KEY (Id),
            -- FK compuesta: valida espacio Y organización en una sola constraint.
            -- La FK a Organizations queda implícita por transitividad (Spaces ya la tiene).
            CONSTRAINT FK_SpaceImages_Spaces FOREIGN KEY (SpaceId, OrganizationId)
                REFERENCES Spaces (Id, OrganizationId) ON DELETE CASCADE
        );

        CREATE INDEX IX_SpaceImages_SpaceId ON SpaceImages (SpaceId, SortOrder);
        CREATE INDEX IX_SpaceImages_OrganizationId ON SpaceImages (OrganizationId);

        PRINT 'Tabla SpaceImages creada.';
    END
    ELSE
        PRINT 'Tabla SpaceImages ya existía: sin cambios.';

    -- 3. Imagen única de recursos.
    IF COL_LENGTH('Resources', 'ImageUrl') IS NULL
    BEGIN
        ALTER TABLE Resources ADD ImageUrl NVARCHAR(300) NULL;
        PRINT 'Columna Resources.ImageUrl agregada.';
    END
    ELSE
        PRINT 'Columna Resources.ImageUrl ya existía: sin cambios.';

    PRINT 'Migración 07 ejecutada correctamente. Revisá y hacé COMMIT manualmente.';

END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    PRINT 'Error: ' + ERROR_MESSAGE();
    PRINT 'Rollback ejecutado. No se aplicó ningún cambio.';
    THROW;
END CATCH;
