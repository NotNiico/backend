-- 06: Check-in configurable por organización.
-- Con CheckinEnabled = 0 (default) las reservas confirmadas NO generan Checkin/QrToken:
-- se agendan de forma instantánea. Con 1, se genera el QR y el ingreso se registra
-- escaneándolo en el kiosk del espacio.

ALTER TABLE Organizations
ADD CheckinEnabled BIT NOT NULL
    CONSTRAINT DF_Organizations_CheckinEnabled DEFAULT 0;
