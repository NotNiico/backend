-- 28: Clave foránea de Users.OrganizationId
-- La migración 05  habia borrado FK_Users_Organizations para volver nullable la columna (los clientes de
-- coworking y el SuperAdmin no tienen organización) y falto agregarla de vuetsa. Una clave foránea
-- admite NULL, así que se recrea igual: los usuarios sin organización siguen con NULL y el resto
-- queda obligado a apuntar a una organización existente.

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Users_Organizations')
BEGIN
    IF EXISTS (SELECT 1 FROM Users u
               WHERE u.OrganizationId IS NOT NULL
                 AND NOT EXISTS (SELECT 1 FROM Organizations o WHERE o.Id = u.OrganizationId))
        THROW 50028, 'Hay usuarios con una organización que no existe: corregilos antes de crear la clave foránea.', 1;

    ALTER TABLE Users ADD CONSTRAINT FK_Users_Organizations
        FOREIGN KEY (OrganizationId) REFERENCES Organizations(Id);

    PRINT 'Clave foránea FK_Users_Organizations creada.';
END
ELSE
    PRINT 'FK_Users_Organizations ya existía: sin cambios.';
GO
