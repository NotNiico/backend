-- DROP SCHEMA dbo;

CREATE SCHEMA dbo;
-- BUSINESS_MANAGEMENT_DB.dbo.Organizations definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Organizations;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Organizations (
	Id int IDENTITY(1,1) NOT NULL,
	Name nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	[Type] nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	CoworkingPublicEnabled bit DEFAULT 0 NOT NULL,
	CheckinEnabled bit DEFAULT 0 NOT NULL,
	CONSTRAINT PK__Organiza__3214EC07797ACB00 PRIMARY KEY (Id)
);


-- BUSINESS_MANAGEMENT_DB.dbo.Roles definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Roles;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Roles (
	Id int IDENTITY(1,1) NOT NULL,
	Name nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Description nvarchar(255) COLLATE Modern_Spanish_CI_AS NULL,
	CONSTRAINT PK__Roles__3214EC07D23AB553 PRIMARY KEY (Id),
	CONSTRAINT UQ__Roles__737584F640A6F09D UNIQUE (Name)
);


-- BUSINESS_MANAGEMENT_DB.dbo.Resources definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Resources;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Resources (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	Name nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Category nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Description nvarchar(500) COLLATE Modern_Spanish_CI_AS NULL,
	Quantity int DEFAULT 1 NOT NULL,
	ImageUrl nvarchar(300) COLLATE Modern_Spanish_CI_AS NULL,
	RequiresApproval bit DEFAULT 0 NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK__Resource__3214EC07B9A56397 PRIMARY KEY (Id),
	CONSTRAINT FK_Resources_Organizations FOREIGN KEY (OrganizationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Organizations(Id)
);
 CREATE NONCLUSTERED INDEX IX_Resources_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.Resources (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE BUSINESS_MANAGEMENT_DB.dbo.Resources WITH NOCHECK ADD CONSTRAINT CK_Resources_Quantity CHECK (([Quantity]>=(0)));


-- BUSINESS_MANAGEMENT_DB.dbo.Spaces definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Spaces;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Spaces (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	Name nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Description nvarchar(500) COLLATE Modern_Spanish_CI_AS NULL,
	Capacity int NOT NULL,
	[Type] nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	HasProjector bit DEFAULT 0 NOT NULL,
	HasSound bit DEFAULT 0 NOT NULL,
	IsCoworking bit DEFAULT 0 NOT NULL,
	RequiresApproval bit DEFAULT 0 NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK__Spaces__3214EC07BAB50BD9 PRIMARY KEY (Id),
	CONSTRAINT UQ_Spaces_Id_Organization UNIQUE (Id, OrganizationId),
	CONSTRAINT FK_Spaces_Organizations FOREIGN KEY (OrganizationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Organizations(Id)
);
 CREATE NONCLUSTERED INDEX IX_Spaces_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.Spaces (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE BUSINESS_MANAGEMENT_DB.dbo.Spaces WITH NOCHECK ADD CONSTRAINT CK_Spaces_Capacity CHECK (([Capacity]>(0)));


CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.SpaceImages (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	SpaceId int NOT NULL,
	Url nvarchar(300) COLLATE Modern_Spanish_CI_AS NOT NULL,
	SortOrder int DEFAULT 0 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK_SpaceImages PRIMARY KEY (Id),
	CONSTRAINT FK_SpaceImages_Spaces FOREIGN KEY (SpaceId, OrganizationId)
		REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Spaces(Id, OrganizationId) ON DELETE CASCADE
);
CREATE NONCLUSTERED INDEX IX_SpaceImages_SpaceId ON BUSINESS_MANAGEMENT_DB.dbo.SpaceImages ( SpaceId ASC, SortOrder ASC );
CREATE NONCLUSTERED INDEX IX_SpaceImages_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.SpaceImages ( OrganizationId ASC );


-- BUSINESS_MANAGEMENT_DB.dbo.Users definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Users;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Users (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NULL,
	RoleId int NOT NULL,
	Email nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	PasswordHash nvarchar(255) COLLATE Modern_Spanish_CI_AS NOT NULL,
	FullName nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	InvitationToken nvarchar(200) COLLATE Modern_Spanish_CI_AS NULL,
	InvitationTokenExpiry datetime NULL,
	ResetToken nvarchar(200) COLLATE Modern_Spanish_CI_AS NULL,
	ResetTokenExpiry datetime NULL,
	MustChangePassword bit DEFAULT 0 NOT NULL,
	CONSTRAINT PK__Users__3214EC07461AF914 PRIMARY KEY (Id),
	CONSTRAINT UQ__Users__A9D1053400D12B7F UNIQUE (Email),
	CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Roles(Id)
);
 CREATE NONCLUSTERED INDEX IX_Users_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.Users (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Users_RoleId ON BUSINESS_MANAGEMENT_DB.dbo.Users (  RoleId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- BUSINESS_MANAGEMENT_DB.dbo.CoworkingRates definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.CoworkingRates;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.CoworkingRates (
	Id int IDENTITY(1,1) NOT NULL,
	SpaceId int NOT NULL,
	Period nvarchar(20) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Price decimal(10,2) NOT NULL,
	Currency nvarchar(10) COLLATE Modern_Spanish_CI_AS DEFAULT 'ARS' NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	OrganizationId int NOT NULL,
	CONSTRAINT PK__Coworkin__3214EC07627C4E63 PRIMARY KEY (Id),
	CONSTRAINT UQ_CoworkingRates UNIQUE (SpaceId,Period),
	CONSTRAINT FK_CoworkingRates_Organizations FOREIGN KEY (OrganizationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Organizations(Id),
	CONSTRAINT FK_CoworkingRates_Space FOREIGN KEY (SpaceId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Spaces(Id) ON DELETE CASCADE
);
 CREATE NONCLUSTERED INDEX IX_CoworkingRates_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.CoworkingRates (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE BUSINESS_MANAGEMENT_DB.dbo.CoworkingRates WITH NOCHECK ADD CONSTRAINT CK_CoworkingRates_Price CHECK (([Price]>=(0)));


-- BUSINESS_MANAGEMENT_DB.dbo.RefreshTokens definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.RefreshTokens;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.RefreshTokens (
	Id int IDENTITY(1,1) NOT NULL,
	UserId int NOT NULL,
	Token nvarchar(200) COLLATE Modern_Spanish_CI_AS NOT NULL,
	ExpiresAt datetime2 NOT NULL,
	IsRevoked bit DEFAULT 0 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK__RefreshT__3214EC0732844DA7 PRIMARY KEY (Id),
	CONSTRAINT UQ_RefreshTokens_Token UNIQUE (Token),
	CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_RefreshTokens_UserId ON BUSINESS_MANAGEMENT_DB.dbo.RefreshTokens (  UserId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- BUSINESS_MANAGEMENT_DB.dbo.Reservations definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Reservations;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Reservations (
	Id int IDENTITY(1,1) NOT NULL,
	UserId int NOT NULL,
	StartTime datetime2 NOT NULL,
	EndTime datetime2 NOT NULL,
	Purpose nvarchar(500) COLLATE Modern_Spanish_CI_AS NULL,
	Status nvarchar(30) COLLATE Modern_Spanish_CI_AS DEFAULT 'Pending' NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	OrganizationId int NOT NULL,
	[Type] nvarchar(20) COLLATE Modern_Spanish_CI_AS NOT NULL,
	TargetId int NOT NULL,
	Quantity int NULL,
	CONSTRAINT PK__Reservat__3214EC07F58944D0 PRIMARY KEY (Id),
	CONSTRAINT FK_Reservations_Organizations FOREIGN KEY (OrganizationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Organizations(Id),
	CONSTRAINT FK_Reservations_Users FOREIGN KEY (UserId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_Reservations_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.Reservations (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Reservations_StartTime ON BUSINESS_MANAGEMENT_DB.dbo.Reservations (  StartTime ASC  , EndTime ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Reservations_Type_TargetId_Time ON BUSINESS_MANAGEMENT_DB.dbo.Reservations (  Type ASC  , TargetId ASC  , StartTime ASC  , EndTime ASC  )  
	 INCLUDE ( Quantity , Status ) 
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Reservations_UserId ON BUSINESS_MANAGEMENT_DB.dbo.Reservations (  UserId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE BUSINESS_MANAGEMENT_DB.dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_Type CHECK (([Type]='Resource' OR [Type]='Space'));
ALTER TABLE BUSINESS_MANAGEMENT_DB.dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_QuantityByType CHECK (([Type]='Space' AND [Quantity] IS NULL OR [Type]='Resource' AND [Quantity] IS NOT NULL AND [Quantity]>(0)));
ALTER TABLE BUSINESS_MANAGEMENT_DB.dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_TimeRange CHECK (([StartTime]<[EndTime]));
ALTER TABLE BUSINESS_MANAGEMENT_DB.dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_Time CHECK (([EndTime]>[StartTime]));


-- BUSINESS_MANAGEMENT_DB.dbo.Approvals definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Approvals;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Approvals (
	Id int IDENTITY(1,1) NOT NULL,
	ReservationId int NOT NULL,
	ApproverId int NULL,
	Status nvarchar(20) COLLATE Modern_Spanish_CI_AS DEFAULT 'Pending' NOT NULL,
	Comments nvarchar(500) COLLATE Modern_Spanish_CI_AS NULL,
	DecidedAt datetime2 NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	OrganizationId int NOT NULL,
	CONSTRAINT PK__Approval__3214EC070F1F04B3 PRIMARY KEY (Id),
	CONSTRAINT UQ__Approval__B7EE5F25E621969A UNIQUE (ReservationId),
	CONSTRAINT FK_Approvals_Approver FOREIGN KEY (ApproverId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Users(Id),
	CONSTRAINT FK_Approvals_Organizations FOREIGN KEY (OrganizationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Organizations(Id),
	CONSTRAINT FK_Approvals_Reservation FOREIGN KEY (ReservationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Reservations(Id) ON DELETE CASCADE
);
 CREATE NONCLUSTERED INDEX IX_Approvals_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.Approvals (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- BUSINESS_MANAGEMENT_DB.dbo.Checkins definition

-- Drop table

-- DROP TABLE BUSINESS_MANAGEMENT_DB.dbo.Checkins;

CREATE TABLE BUSINESS_MANAGEMENT_DB.dbo.Checkins (
	Id int IDENTITY(1,1) NOT NULL,
	ReservationId int NOT NULL,
	QrToken nvarchar(255) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CheckedInAt datetime2 NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	OrganizationId int NOT NULL,
	CONSTRAINT PK__Checkins__3214EC0709F0DA0A PRIMARY KEY (Id),
	CONSTRAINT UQ__Checkins__517D24C5FEA7F44A UNIQUE (QrToken),
	CONSTRAINT UQ__Checkins__B7EE5F25B5D52485 UNIQUE (ReservationId),
	CONSTRAINT FK_Checkins_Organizations FOREIGN KEY (OrganizationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Organizations(Id),
	CONSTRAINT FK_Checkins_Reservation FOREIGN KEY (ReservationId) REFERENCES BUSINESS_MANAGEMENT_DB.dbo.Reservations(Id) ON DELETE CASCADE
);
 CREATE NONCLUSTERED INDEX IX_Checkins_OrganizationId ON BUSINESS_MANAGEMENT_DB.dbo.Checkins (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- Insert -- Insert inicial con Organizaciones
 data into Organizations
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Organizations
(Id, Name, [Type], CreatedAt, IsActive, CoworkingPublicEnabled)
VALUES(1, N'CocaCola', N'Empresa', '2026-04-18 20:38:16.119', 1, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Organizations
(Id, Name, [Type], CreatedAt, IsActive, CoworkingPublicEnabled)
VALUES(2, N'Microsoft', N'Empresa', '2026-04-18 20:38:16.399', 1, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Organizations
(Id, Name, [Type], CreatedAt, IsActive, CoworkingPublicEnabled)
VALUES(3, N'Bookly', N'Empresa', '2026-06-03 21:34:57.616', 1, 1);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Organizations
(Id, Name, [Type], CreatedAt, IsActive, CoworkingPublicEnabled)
VALUES(4, N'Roomble', N'Startup', '2026-06-03 21:34:57.616', 1, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Organizations
(Id, Name, [Type], CreatedAt, IsActive, CoworkingPublicEnabled)
VALUES(5, N'Apple', N'Company', '2026-06-06 22:45:37.913', 1, 0);

-- Insert inicial con recursos
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Resources
(Id, OrganizationId, Name, Category, Description, Quantity, RequiresApproval, IsActive, CreatedAt)
VALUES(1, 1, N'Macbook Pro M5', N'Notebooks', N'Computadoras portatiles', 5, 1, 0, '2026-05-01 22:45:51.675');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Resources
(Id, OrganizationId, Name, Category, Description, Quantity, RequiresApproval, IsActive, CreatedAt)
VALUES(2, 1, N'Macbook Pro M5', N'Laptop', N'notebook', 5, 1, 1, '2026-06-02 22:39:01.653');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Resources
(Id, OrganizationId, Name, Category, Description, Quantity, RequiresApproval, IsActive, CreatedAt)
VALUES(3, 1, N'Ipad Air 11"', N'Ipad', N'', 3, 1, 1, '2026-06-02 22:39:48.699');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Resources
(Id, OrganizationId, Name, Category, Description, Quantity, RequiresApproval, IsActive, CreatedAt)
VALUES(4, 1, N'Proyector test', N'Visual test', N'asd', 2, 0, 1, '2026-06-02 22:40:20.005');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Resources
(Id, OrganizationId, Name, Category, Description, Quantity, RequiresApproval, IsActive, CreatedAt)
VALUES(5, 1, N'test 1', N'tests', N'', 1, 0, 1, '2026-06-02 22:49:33.079');


-- Insert inicial con Roles
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Roles
(Id, Name, Description)
VALUES(1, N'Administrador', N'Gestiona espacios, recursos, usuarios y reglas de la organización');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Roles
(Id, Name, Description)
VALUES(2, N'Empleado', N'Puede reservar espacios y recursos internos');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Roles
(Id, Name, Description)
VALUES(3, N'EmpleadoExterno', N'Puede reservar escritorios y salas de coworking');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Roles
(Id, Name, Description)
VALUES(4, N'SuperAdmin', N'Acceso total al sistema. Solo equipo Optimeet.');


-- Insert inicial con Espacios
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Spaces
(Id, OrganizationId, Name, Description, Capacity, [Type], HasProjector, HasSound, IsCoworking, RequiresApproval, IsActive, CreatedAt)
VALUES(1, 1, N'Auditorio', NULL, 100, N'Sala', 0, 0, 1, 1, 1, '2026-05-01 22:57:48.373');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Spaces
(Id, OrganizationId, Name, Description, Capacity, [Type], HasProjector, HasSound, IsCoworking, RequiresApproval, IsActive, CreatedAt)
VALUES(2, 1, N'test', N'test', 2, N'Sala', 0, 0, 0, 0, 0, '2026-06-03 00:47:27.851');
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Spaces
(Id, OrganizationId, Name, Description, Capacity, [Type], HasProjector, HasSound, IsCoworking, RequiresApproval, IsActive, CreatedAt)
VALUES(3, 1, N'Sala con proyector', N'', 1, N'Sala', 1, 1, 0, 0, 1, '2026-06-04 21:41:48.561');


-- Insert inicial con Usuarios de prueba pertenecientes a distintas organizaciones y roles
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(2, 1, 1, N'admin@optimeet.com', N'$2a$11$W2RmHSZu0BSpQEOdB13i/.sx1toSY5GWBKy66rfXyuXRzSzyrjhCa', N'Nicolas Carbone', '2026-04-18 20:40:40.404', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(3, 1, 2, N'employee@optimeet.com', N'$2a$11$s.al8nnR49KJ8.eoLZJAn.0BuHcrH1SvW/gsIuq.VGV52utUlVO4G', N'Nicolas', '2026-04-20 22:55:39.040', 1, NULL, NULL, N'HTbhywGAsVa94vejYg5S4buX2W6IG3r15ECciEhnaRDtbQiAkLmgKGSXAKoHCIlQ', '2026-06-08 23:50:25.303', 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(4, 2, 1, N'admin@bookly.com', N'$2a$11$RdzCKk.OxQf.69CVx/hWb.51Ea3BpcmrwWgh9P31mSYeJbVEW/hSW', N'Leo Messi', '2026-06-01 22:47:02.473', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(6, 3, 1, N'lucas.martinez@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Lucas Martínez', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(7, 3, 2, N'valentina.lopez@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Valentina López', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(8, 3, 2, N'matias.garcia@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Matías García', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(9, 3, 2, N'camila.rodriguez@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Camila Rodríguez', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(10, 3, 2, N'nicolas.perez@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Nicolás Pérez', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(11, 3, 3, N'sofia.gonzalez@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Sofía González', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(12, 3, 2, N'joaquin.fernandez@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Joaquín Fernández', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(13, 3, 3, N'lucia.torres@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Lucía Torres', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(14, 3, 2, N'tomas.diaz@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Tomás Díaz', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(15, 3, 2, N'martina.ruiz@bookly.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Martina Ruiz', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(16, 4, 1, N'agustin.morales@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Agustín Morales', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(17, 4, 2, N'florencia.vargas@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Florencia Vargas', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(18, 4, 2, N'ignacio.castro@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Ignacio Castro', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(19, 4, 2, N'emilia.ramos@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Emilia Ramos', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(20, 4, 2, N'felipe.herrera@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Felipe Herrera', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(21, 4, 3, N'catalina.sanchez@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Catalina Sánchez', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(22, 4, 2, N'benjamin.ortiz@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Benjamín Ortiz', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(23, 4, 2, N'isabella.vega@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Isabella Vega', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(24, 4, 3, N'santiago.nunez@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Santiago Núñez', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(25, 4, 2, N'valeria.medina@roomble.com', N'$2a$11$q5wy42Vvxzpspx63V97xpu8TRBjwDXjQNQhlvMpLXPCgqNxQAPdJe', N'Valeria Medina', '2026-06-03 21:35:12.877', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(26, 1, 2, N'nuevo.empleado@optimeet.com', N'', N'Nuevo empleado', '2026-06-06 22:04:06.377', 0, N'9A4AEvb86C5cknfvyZabGSxsmvXUUmXB1SuaQyW/4F2oSOMjbf35wgOiYzdE/VK2', '2026-06-09 22:04:06.360', NULL, NULL, 1);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(27, 1, 2, N'empleado2@optimeet.com', N'', N'segundo empleado', '2026-06-06 22:11:33.532', 0, N'1Vuj1lWekjIELddjE5gC9FCP+P2lseMG7UptN9tvp7bPtsOr7MSywBBPk697zXfD', '2026-06-09 22:11:33.490', NULL, NULL, 1);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(28, 5, 1, N'admin@apple.com', N'$2a$11$BWI18LSzl8oIG7K0jw3A5.iBTrOfDvIVUSsRNL53SHhSAYojgBeUW', N'Tim Cook', '2026-06-06 22:46:14.751', 1, NULL, NULL, NULL, NULL, 0);
INSERT INTO BUSINESS_MANAGEMENT_DB.dbo.Users
(Id, OrganizationId, RoleId, Email, PasswordHash, FullName, CreatedAt, IsActive, InvitationToken, InvitationTokenExpiry, ResetToken, ResetTokenExpiry, MustChangePassword)
VALUES(29, 5, 2, N'employee@apple.com', N'$2a$11$PzVFFCvk./YJ1UisIJzhRe62B0Vn9B/uW.AXaB5XpGPJbYrWrUlgO', N'first employee', '2026-06-06 22:51:45.551', 1, NULL, NULL, NULL, NULL, 0);