-- 23: Inicio de sesión con Google
-- Guarda en Users el identificador que Google le da a cada cuenta (el "sub" del token). El
-- usuario se reconoce por ese valor y no por el email, que puede cambiar del lado de Google.
-- Los usuarios que solo entran con Google quedan con PasswordHash vacío, igual que una cuenta
-- sin activar: no pueden ingresar con contraseña hasta crear una.

SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.Users', 'GoogleSubject') IS NULL
BEGIN
    ALTER TABLE Users ADD GoogleSubject NVARCHAR(255) NULL;

    EXEC('CREATE UNIQUE INDEX UX_Users_GoogleSubject ON Users (GoogleSubject) WHERE GoogleSubject IS NOT NULL');

    PRINT 'Columna Users.GoogleSubject creada.';
END
ELSE
    PRINT 'Users.GoogleSubject ya existía: sin cambios.';
GO
