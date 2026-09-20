-- Duracion minima y maxima de reserva por espacio, en minutos.

IF COL_LENGTH('dbo.Spaces', 'MinDurationMinutes') IS NULL
    ALTER TABLE Spaces ADD MinDurationMinutes INT NOT NULL
        CONSTRAINT DF_Spaces_MinDurationMinutes DEFAULT 60;

IF COL_LENGTH('dbo.Spaces', 'MaxDurationMinutes') IS NULL
    ALTER TABLE Spaces ADD MaxDurationMinutes INT NOT NULL
        CONSTRAINT DF_Spaces_MaxDurationMinutes DEFAULT 720;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Spaces_DurationLimits')
    ALTER TABLE Spaces ADD CONSTRAINT CK_Spaces_DurationLimits
        CHECK (MinDurationMinutes >= 5 AND MaxDurationMinutes >= MinDurationMinutes AND MaxDurationMinutes <= 1440);
