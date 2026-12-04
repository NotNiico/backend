SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Roles ON;

INSERT INTO dbo.Roles (Id, Name, Description)
SELECT v.Id, v.Name, v.Description
FROM (VALUES
    (1, 'Administrador', 'Gestiona espacios, recursos y usuarios de su organizacion.'),
    (2, 'Empleado', 'Reserva espacios y recursos desde la app mobile.'),
    (3, 'EmpleadoExterno', 'Cliente de coworking de la web publica.'),
    (4, 'SuperAdmin', 'Equipo de Optimeet. Administra las organizaciones.')
) AS v (Id, Name, Description)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.Id = v.Id OR r.Name = v.Name);

SET IDENTITY_INSERT dbo.Roles OFF;

SELECT Id, Name FROM dbo.Roles ORDER BY Id;
