SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

-- dbo.Organizations definition

-- Drop table

-- DROP TABLE dbo.Organizations;

CREATE TABLE dbo.Organizations (
	Id int IDENTITY(1,1) NOT NULL,
	Name nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	[Type] nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	CoworkingPublicEnabled bit DEFAULT 0 NOT NULL,
	CheckinEnabled bit DEFAULT 0 NOT NULL,
	TimeZoneId nvarchar(64) COLLATE Modern_Spanish_CI_AS DEFAULT 'America/Argentina/Buenos_Aires' NOT NULL,
	Address nvarchar(200) COLLATE Modern_Spanish_CI_AS NULL,
	Neighborhood nvarchar(80) COLLATE Modern_Spanish_CI_AS NULL,
	City nvarchar(80) COLLATE Modern_Spanish_CI_AS NULL,
	Latitude decimal(9,6) NULL,
	Longitude decimal(9,6) NULL,
	CommissionPercent decimal(5,2) NULL,
	ArchivedAt datetime2 NULL,
	CONSTRAINT PK__Organiza__3214EC07797ACB00 PRIMARY KEY (Id)
);
ALTER TABLE dbo.Organizations WITH NOCHECK ADD CONSTRAINT CK_Organizations_CommissionPercent CHECK (([CommissionPercent]>=(0) AND [CommissionPercent]<=(30)));


-- dbo.Roles definition

-- Drop table

-- DROP TABLE dbo.Roles;

CREATE TABLE dbo.Roles (
	Id int IDENTITY(1,1) NOT NULL,
	Name nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Description nvarchar(255) COLLATE Modern_Spanish_CI_AS NULL,
	CONSTRAINT PK__Roles__3214EC07D23AB553 PRIMARY KEY (Id),
	CONSTRAINT UQ__Roles__737584F640A6F09D UNIQUE (Name)
);


-- dbo.Resources definition

-- Drop table

-- DROP TABLE dbo.Resources;

CREATE TABLE dbo.Resources (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	Name nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Category nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Description nvarchar(500) COLLATE Modern_Spanish_CI_AS NULL,
	Quantity int DEFAULT 1 NOT NULL,
	RequiresApproval bit DEFAULT 0 NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	ImageUrl nvarchar(300) COLLATE Modern_Spanish_CI_AS NULL,
	BookingMode nvarchar(20) COLLATE Modern_Spanish_CI_AS DEFAULT 'Hourly' NOT NULL,
	MinDurationMinutes int DEFAULT 60 NOT NULL,
	MaxDurationMinutes int DEFAULT 720 NOT NULL,
	MinDurationDays int DEFAULT 1 NOT NULL,
	MaxDurationDays int DEFAULT 30 NOT NULL,
	ArchivedAt datetime2 NULL,
	CONSTRAINT PK__Resource__3214EC07B9A56397 PRIMARY KEY (Id),
	CONSTRAINT FK_Resources_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id)
);
 CREATE NONCLUSTERED INDEX IX_Resources_OrganizationId ON dbo.Resources (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.Resources WITH NOCHECK ADD CONSTRAINT CK_Resources_Quantity CHECK (([Quantity]>=(0)));
ALTER TABLE dbo.Resources WITH NOCHECK ADD CONSTRAINT CK_Resources_BookingMode CHECK (([BookingMode]='Daily' OR [BookingMode]='Hourly'));


-- dbo.Spaces definition

-- Drop table

-- DROP TABLE dbo.Spaces;

CREATE TABLE dbo.Spaces (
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
	MinDurationMinutes int DEFAULT 60 NOT NULL,
	MaxDurationMinutes int DEFAULT 720 NOT NULL,
	ArchivedAt datetime2 NULL,
	CONSTRAINT PK__Spaces__3214EC07BAB50BD9 PRIMARY KEY (Id),
	CONSTRAINT UQ_Spaces_Id_Organization UNIQUE (Id,OrganizationId),
	CONSTRAINT FK_Spaces_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id)
);
 CREATE NONCLUSTERED INDEX IX_Spaces_OrganizationId ON dbo.Spaces (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.Spaces WITH NOCHECK ADD CONSTRAINT CK_Spaces_DurationLimits CHECK (([MinDurationMinutes]>=(5) AND [MaxDurationMinutes]>=[MinDurationMinutes] AND [MaxDurationMinutes]<=(1440)));
ALTER TABLE dbo.Spaces WITH NOCHECK ADD CONSTRAINT CK_Spaces_Capacity CHECK (([Capacity]>(0)));


-- dbo.Users definition

-- Drop table

-- DROP TABLE dbo.Users;

CREATE TABLE dbo.Users (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NULL,
	RoleId int NOT NULL,
	Email nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	PasswordHash nvarchar(255) COLLATE Modern_Spanish_CI_AS NOT NULL,
	FullName nvarchar(150) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	MustChangePassword bit DEFAULT 0 NOT NULL,
	GoogleSubject nvarchar(255) COLLATE Modern_Spanish_CI_AS NULL,
	CONSTRAINT PK__Users__3214EC07461AF914 PRIMARY KEY (Id),
	CONSTRAINT UQ__Users__A9D1053400D12B7F UNIQUE (Email),
	CONSTRAINT FK_Users_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id)
);
 CREATE NONCLUSTERED INDEX IX_Users_OrganizationId ON dbo.Users (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Users_RoleId ON dbo.Users (  RoleId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE UNIQUE NONCLUSTERED INDEX UX_Users_GoogleSubject ON dbo.Users (  GoogleSubject ASC  )  
	 WHERE  ([GoogleSubject] IS NOT NULL)
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- dbo.CoworkingRates definition

-- Drop table

-- DROP TABLE dbo.CoworkingRates;

CREATE TABLE dbo.CoworkingRates (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	SpaceId int NOT NULL,
	HourlyPrice decimal(10,2) NOT NULL,
	DailyPrice decimal(10,2) NULL,
	Currency nvarchar(10) COLLATE Modern_Spanish_CI_AS DEFAULT 'ARS' NOT NULL,
	UpdatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK_CoworkingRates PRIMARY KEY (Id),
	CONSTRAINT UQ_CoworkingRates_Space UNIQUE (SpaceId),
	CONSTRAINT FK_CoworkingRates_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_CoworkingRates_Spaces FOREIGN KEY (SpaceId) REFERENCES dbo.Spaces(Id) ON DELETE CASCADE
);
 CREATE NONCLUSTERED INDEX IX_CoworkingRates_OrganizationId ON dbo.CoworkingRates (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.CoworkingRates WITH NOCHECK ADD CONSTRAINT CK_CoworkingRates_HourlyPrice CHECK (([HourlyPrice]>=(0)));
ALTER TABLE dbo.CoworkingRates WITH NOCHECK ADD CONSTRAINT CK_CoworkingRates_DailyPrice CHECK (([DailyPrice] IS NULL OR [DailyPrice]>=(0)));


-- dbo.RefreshTokens definition

-- Drop table

-- DROP TABLE dbo.RefreshTokens;

CREATE TABLE dbo.RefreshTokens (
	Id int IDENTITY(1,1) NOT NULL,
	UserId int NOT NULL,
	Token nvarchar(200) COLLATE Modern_Spanish_CI_AS NOT NULL,
	ExpiresAt datetime2 NOT NULL,
	IsRevoked bit DEFAULT 0 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK__RefreshT__3214EC0732844DA7 PRIMARY KEY (Id),
	CONSTRAINT UQ_RefreshTokens_Token UNIQUE (Token),
	CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_RefreshTokens_UserId ON dbo.RefreshTokens (  UserId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- dbo.Reservations definition

-- Drop table

-- DROP TABLE dbo.Reservations;

CREATE TABLE dbo.Reservations (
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
	HoldUntil datetime2 NULL,
	CONSTRAINT PK__Reservat__3214EC07F58944D0 PRIMARY KEY (Id),
	CONSTRAINT FK_Reservations_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_Reservations_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_Reservations_OrganizationId ON dbo.Reservations (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Reservations_StartTime ON dbo.Reservations (  StartTime ASC  , EndTime ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Reservations_Type_TargetId_Time ON dbo.Reservations (  Type ASC  , TargetId ASC  , StartTime ASC  , EndTime ASC  )  
	 INCLUDE ( Quantity , Status ) 
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_Reservations_UserId ON dbo.Reservations (  UserId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_Type CHECK (([Type]='Resource' OR [Type]='Space'));
ALTER TABLE dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_QuantityByType CHECK (([Type]='Space' AND [Quantity] IS NULL OR [Type]='Resource' AND [Quantity] IS NOT NULL AND [Quantity]>(0)));
ALTER TABLE dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_TimeRange CHECK (([StartTime]<[EndTime]));
ALTER TABLE dbo.Reservations WITH NOCHECK ADD CONSTRAINT CK_Reservations_Time CHECK (([EndTime]>[StartTime]));


-- dbo.ResourceBusinessHours definition

-- Drop table

-- DROP TABLE dbo.ResourceBusinessHours;

CREATE TABLE dbo.ResourceBusinessHours (
	Id int IDENTITY(1,1) NOT NULL,
	ResourceId int NOT NULL,
	DayOfWeek tinyint NOT NULL,
	IsOpen bit NOT NULL,
	OpenTime time(0) NOT NULL,
	CloseTime time(0) NOT NULL,
	CONSTRAINT PK_ResourceBusinessHours PRIMARY KEY (Id),
	CONSTRAINT UQ_ResourceBusinessHours_Resource_Day UNIQUE (ResourceId,DayOfWeek),
	CONSTRAINT FK_ResourceBusinessHours_Resources FOREIGN KEY (ResourceId) REFERENCES dbo.Resources(Id)
);
ALTER TABLE dbo.ResourceBusinessHours WITH NOCHECK ADD CONSTRAINT CK_ResourceBusinessHours_DayOfWeek CHECK (([DayOfWeek]>=(0) AND [DayOfWeek]<=(6)));
ALTER TABLE dbo.ResourceBusinessHours WITH NOCHECK ADD CONSTRAINT CK_ResourceBusinessHours_Range CHECK (([OpenTime]<[CloseTime]));


-- dbo.SpaceBusinessHours definition

-- Drop table

-- DROP TABLE dbo.SpaceBusinessHours;

CREATE TABLE dbo.SpaceBusinessHours (
	Id int IDENTITY(1,1) NOT NULL,
	SpaceId int NOT NULL,
	DayOfWeek tinyint NOT NULL,
	IsOpen bit NOT NULL,
	OpenTime time(0) NOT NULL,
	CloseTime time(0) NOT NULL,
	CONSTRAINT PK_SpaceBusinessHours PRIMARY KEY (Id),
	CONSTRAINT UQ_SpaceBusinessHours_Space_Day UNIQUE (SpaceId,DayOfWeek),
	CONSTRAINT FK_SpaceBusinessHours_Spaces FOREIGN KEY (SpaceId) REFERENCES dbo.Spaces(Id)
);
ALTER TABLE dbo.SpaceBusinessHours WITH NOCHECK ADD CONSTRAINT CK_SpaceBusinessHours_DayOfWeek CHECK (([DayOfWeek]>=(0) AND [DayOfWeek]<=(6)));
ALTER TABLE dbo.SpaceBusinessHours WITH NOCHECK ADD CONSTRAINT CK_SpaceBusinessHours_Range CHECK (([OpenTime]<[CloseTime]));


-- dbo.SpaceImages definition

-- Drop table

-- DROP TABLE dbo.SpaceImages;

CREATE TABLE dbo.SpaceImages (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	SpaceId int NOT NULL,
	Url nvarchar(300) COLLATE Modern_Spanish_CI_AS NOT NULL,
	SortOrder int DEFAULT 0 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK_SpaceImages PRIMARY KEY (Id),
	CONSTRAINT FK_SpaceImages_Spaces FOREIGN KEY (SpaceId,OrganizationId) REFERENCES dbo.Spaces(Id,OrganizationId) ON DELETE CASCADE
);
 CREATE NONCLUSTERED INDEX IX_SpaceImages_OrganizationId ON dbo.SpaceImages (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_SpaceImages_SpaceId ON dbo.SpaceImages (  SpaceId ASC  , SortOrder ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- dbo.UserTokens definition

-- Drop table

-- DROP TABLE dbo.UserTokens;

CREATE TABLE dbo.UserTokens (
	Id int IDENTITY(1,1) NOT NULL,
	UserId int NOT NULL,
	Purpose nvarchar(30) COLLATE Modern_Spanish_CI_AS NOT NULL,
	TokenHash char(64) COLLATE Modern_Spanish_CI_AS NOT NULL,
	NewEmail nvarchar(150) COLLATE Modern_Spanish_CI_AS NULL,
	ExpiresAt datetime2 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	UsedAt datetime2 NULL,
	CONSTRAINT PK_UserTokens PRIMARY KEY (Id),
	CONSTRAINT FK_UserTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_UserTokens_UserId_Purpose ON dbo.UserTokens (  UserId ASC  , Purpose ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE UNIQUE NONCLUSTERED INDEX UX_UserTokens_TokenHash ON dbo.UserTokens (  TokenHash ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.UserTokens WITH NOCHECK ADD CONSTRAINT CK_UserTokens_Purpose CHECK (([Purpose]='EmailChange' OR [Purpose]='PasswordReset' OR [Purpose]='Invitation'));


-- dbo.Approvals definition

-- Drop table

-- DROP TABLE dbo.Approvals;

CREATE TABLE dbo.Approvals (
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
	CONSTRAINT FK_Approvals_Approver FOREIGN KEY (ApproverId) REFERENCES dbo.Users(Id),
	CONSTRAINT FK_Approvals_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_Approvals_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservations(Id) ON DELETE CASCADE
);
 CREATE NONCLUSTERED INDEX IX_Approvals_OrganizationId ON dbo.Approvals (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- dbo.Checkins definition

-- Drop table

-- DROP TABLE dbo.Checkins;

CREATE TABLE dbo.Checkins (
	Id int IDENTITY(1,1) NOT NULL,
	ReservationId int NOT NULL,
	Code nvarchar(255) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CheckedInAt datetime2 NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	OrganizationId int NOT NULL,
	CONSTRAINT PK__Checkins__3214EC0709F0DA0A PRIMARY KEY (Id),
	CONSTRAINT UQ__Checkins__517D24C5FEA7F44A UNIQUE (Code),
	CONSTRAINT UQ__Checkins__B7EE5F25B5D52485 UNIQUE (ReservationId),
	CONSTRAINT FK_Checkins_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_Checkins_Reservation FOREIGN KEY (ReservationId) REFERENCES dbo.Reservations(Id) ON DELETE CASCADE
);
 CREATE NONCLUSTERED INDEX IX_Checkins_OrganizationId ON dbo.Checkins (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;


-- dbo.Payments definition

-- Drop table

-- DROP TABLE dbo.Payments;

CREATE TABLE dbo.Payments (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	ReservationId int NOT NULL,
	Amount decimal(10,2) NOT NULL,
	Currency nvarchar(10) COLLATE Modern_Spanish_CI_AS DEFAULT 'ARS' NOT NULL,
	Status nvarchar(20) COLLATE Modern_Spanish_CI_AS DEFAULT 'Pending' NOT NULL,
	ProviderPaymentId nvarchar(100) COLLATE Modern_Spanish_CI_AS NULL,
	StatusDetail nvarchar(200) COLLATE Modern_Spanish_CI_AS NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	UpdatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	RefundedAt datetime2 NULL,
	Provider nvarchar(20) COLLATE Modern_Spanish_CI_AS DEFAULT 'Simulated' NOT NULL,
	CardBrand nvarchar(20) COLLATE Modern_Spanish_CI_AS NULL,
	CardLast4 char(4) COLLATE Modern_Spanish_CI_AS NULL,
	PaidAt datetime2 NULL,
	AttemptCount int DEFAULT 0 NOT NULL,
	CommissionPercent decimal(5,2) NULL,
	CommissionAmount decimal(10,2) NULL,
	CONSTRAINT PK_Payments PRIMARY KEY (Id),
	CONSTRAINT UQ_Payments_Reservation UNIQUE (ReservationId),
	CONSTRAINT FK_Payments_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_Payments_Reservations FOREIGN KEY (ReservationId) REFERENCES dbo.Reservations(Id)
);
 CREATE NONCLUSTERED INDEX IX_Payments_OrganizationId ON dbo.Payments (  OrganizationId ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE UNIQUE NONCLUSTERED INDEX UX_Payments_ProviderPaymentId ON dbo.Payments (  ProviderPaymentId ASC  )  
	 WHERE  ([ProviderPaymentId] IS NOT NULL)
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.Payments WITH NOCHECK ADD CONSTRAINT CK_Payments_Status CHECK (([Status]='Refunded' OR [Status]='Rejected' OR [Status]='Approved' OR [Status]='Pending'));
ALTER TABLE dbo.Payments WITH NOCHECK ADD CONSTRAINT CK_Payments_Amount CHECK (([Amount]>=(0)));
ALTER TABLE dbo.Payments WITH NOCHECK ADD CONSTRAINT CK_Payments_Commission CHECK (([CommissionAmount] IS NULL OR [CommissionAmount]>=(0) AND [CommissionAmount]<=[Amount]));


-- dbo.PayoutAccounts definition

-- Drop table

-- DROP TABLE dbo.PayoutAccounts;

CREATE TABLE dbo.PayoutAccounts (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	AccountNumber char(22) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Alias nvarchar(20) COLLATE Modern_Spanish_CI_AS NULL,
	HolderName nvarchar(100) COLLATE Modern_Spanish_CI_AS NOT NULL,
	HolderTaxId char(11) COLLATE Modern_Spanish_CI_AS NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CreatedByUserId int NOT NULL,
	DeactivatedAt datetime2 NULL,
	CONSTRAINT PK_PayoutAccounts PRIMARY KEY (Id),
	CONSTRAINT FK_PayoutAccounts_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_PayoutAccounts_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id)
);
 CREATE UNIQUE NONCLUSTERED INDEX UX_PayoutAccounts_ActivePerOrganization ON dbo.PayoutAccounts (  OrganizationId ASC  )  
	 WHERE  ([IsActive]=(1))
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.PayoutAccounts WITH NOCHECK ADD CONSTRAINT CK_PayoutAccounts_AccountNumber CHECK ((NOT [AccountNumber] like '%[^0-9]%'));
ALTER TABLE dbo.PayoutAccounts WITH NOCHECK ADD CONSTRAINT CK_PayoutAccounts_HolderTaxId CHECK ((NOT [HolderTaxId] like '%[^0-9]%'));


-- dbo.Payouts definition

-- Drop table

-- DROP TABLE dbo.Payouts;

CREATE TABLE dbo.Payouts (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	PayoutAccountId int NOT NULL,
	Kind nvarchar(10) COLLATE Modern_Spanish_CI_AS NOT NULL,
	PeriodStart datetime2 NOT NULL,
	PeriodEnd datetime2 NOT NULL,
	Amount decimal(10,2) NOT NULL,
	Currency nvarchar(10) COLLATE Modern_Spanish_CI_AS DEFAULT 'ARS' NOT NULL,
	TransferId nvarchar(30) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CreatedByUserId int NULL,
	CONSTRAINT PK_Payouts PRIMARY KEY (Id),
	CONSTRAINT UQ_Payouts_TransferId UNIQUE (TransferId),
	CONSTRAINT FK_Payouts_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_Payouts_PayoutAccounts FOREIGN KEY (PayoutAccountId) REFERENCES dbo.PayoutAccounts(Id),
	CONSTRAINT FK_Payouts_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_Payouts_Organization_CreatedAt ON dbo.Payouts (  OrganizationId ASC  , CreatedAt ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE UNIQUE NONCLUSTERED INDEX UX_Payouts_MonthlyPerPeriod ON dbo.Payouts (  OrganizationId ASC  , PeriodEnd ASC  )  
	 WHERE  ([Kind]='Monthly')
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.Payouts WITH NOCHECK ADD CONSTRAINT CK_Payouts_Kind CHECK (([Kind]='Manual' OR [Kind]='Monthly'));
ALTER TABLE dbo.Payouts WITH NOCHECK ADD CONSTRAINT CK_Payouts_Amount CHECK (([Amount]>(0)));
ALTER TABLE dbo.Payouts WITH NOCHECK ADD CONSTRAINT CK_Payouts_Period CHECK (([PeriodStart]<[PeriodEnd]));


-- dbo.PayoutNotices definition

-- Drop table

-- DROP TABLE dbo.PayoutNotices;

CREATE TABLE dbo.PayoutNotices (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	PeriodEnd datetime2 NOT NULL,
	Kind nvarchar(30) COLLATE Modern_Spanish_CI_AS NOT NULL,
	SentAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK_PayoutNotices PRIMARY KEY (Id),
	CONSTRAINT UQ_PayoutNotices_Organization_Period_Kind UNIQUE (OrganizationId,PeriodEnd,Kind),
	CONSTRAINT FK_PayoutNotices_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id)
);
ALTER TABLE dbo.PayoutNotices WITH NOCHECK ADD CONSTRAINT CK_PayoutNotices_Kind CHECK (([Kind]='NothingDue' OR [Kind]='MissingAccount'));


-- dbo.LedgerEntries definition

-- Drop table

-- DROP TABLE dbo.LedgerEntries;

CREATE TABLE dbo.LedgerEntries (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	PaymentId int NULL,
	ReservationId int NULL,
	Account nvarchar(20) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Kind nvarchar(30) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Amount decimal(10,2) NOT NULL,
	Currency nvarchar(10) COLLATE Modern_Spanish_CI_AS DEFAULT 'ARS' NOT NULL,
	Description nvarchar(200) COLLATE Modern_Spanish_CI_AS NULL,
	OccurredAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	PayoutId int NULL,
	CONSTRAINT PK_LedgerEntries PRIMARY KEY (Id),
	CONSTRAINT FK_LedgerEntries_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_LedgerEntries_Payments FOREIGN KEY (PaymentId) REFERENCES dbo.Payments(Id),
	CONSTRAINT FK_LedgerEntries_Reservations FOREIGN KEY (ReservationId) REFERENCES dbo.Reservations(Id),
	CONSTRAINT FK_LedgerEntries_Payouts FOREIGN KEY (PayoutId) REFERENCES dbo.Payouts(Id)
)
WITH (LEDGER = ON (APPEND_ONLY = ON));
 CREATE NONCLUSTERED INDEX IX_LedgerEntries_Account_OccurredAt ON dbo.LedgerEntries (  Account ASC  , OccurredAt ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_LedgerEntries_Org_OccurredAt ON dbo.LedgerEntries (  OrganizationId ASC  , OccurredAt ASC  )  
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE UNIQUE NONCLUSTERED INDEX UX_LedgerEntries_Payment_Kind ON dbo.LedgerEntries (  PaymentId ASC  , Kind ASC  )  
	 WHERE  ([PaymentId] IS NOT NULL)
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.LedgerEntries WITH NOCHECK ADD CONSTRAINT CK_LedgerEntries_Account CHECK (([Account]='Platform' OR [Account]='Organization'));
ALTER TABLE dbo.LedgerEntries WITH NOCHECK ADD CONSTRAINT CK_LedgerEntries_Kind CHECK (([Kind]='Payout' OR [Kind]='CommissionReversal' OR [Kind]='Refund' OR [Kind]='Commission' OR [Kind]='Sale'));


-- dbo.Plans definition

-- Drop table

-- DROP TABLE dbo.Plans;

CREATE TABLE dbo.Plans (
	Id int IDENTITY(1,1) NOT NULL,
	Code nvarchar(20) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Name nvarchar(50) COLLATE Modern_Spanish_CI_AS NOT NULL,
	MonthlyPrice decimal(10,2) NOT NULL,
	Currency nvarchar(10) COLLATE Modern_Spanish_CI_AS DEFAULT 'ARS' NOT NULL,
	MaxSpaces int NULL,
	MaxResources int NULL,
	MaxUsers int NULL,
	CoworkingEnabled bit NOT NULL,
	CheckinEnabled bit NOT NULL,
	ReportsEnabled bit NOT NULL,
	TrialDays int NULL,
	SortOrder int NOT NULL,
	IsActive bit DEFAULT 1 NOT NULL,
	UpdatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK_Plans PRIMARY KEY (Id),
	CONSTRAINT UQ_Plans_Code UNIQUE (Code)
);
ALTER TABLE dbo.Plans WITH NOCHECK ADD CONSTRAINT CK_Plans_MonthlyPrice CHECK (([MonthlyPrice]>=(0) AND [MonthlyPrice]=round([MonthlyPrice],(0))));
ALTER TABLE dbo.Plans WITH NOCHECK ADD CONSTRAINT CK_Plans_Limits CHECK ((([MaxSpaces] IS NULL OR [MaxSpaces]>=(0)) AND ([MaxResources] IS NULL OR [MaxResources]>=(0)) AND ([MaxUsers] IS NULL OR [MaxUsers]>=(1))));
ALTER TABLE dbo.Plans WITH NOCHECK ADD CONSTRAINT CK_Plans_TrialDays CHECK (([TrialDays] IS NULL OR [TrialDays]>=(1) AND [TrialDays]<=(365)));

INSERT INTO dbo.Plans (Code, Name, MonthlyPrice, MaxSpaces, MaxResources, MaxUsers, CoworkingEnabled, CheckinEnabled, ReportsEnabled, TrialDays, SortOrder) VALUES
	('Demo', 'Demo', 0, 3, 3, 10, 1, 1, 1, 30, 1),
	('Lite', 'Lite', 59900, 10, 10, 50, 0, 0, 0, NULL, 2),
	('Pro', 'Pro', 109900, 25, 25, 150, 0, 1, 1, NULL, 3),
	('Premium', 'Premium', 179900, NULL, NULL, NULL, 1, 1, 1, NULL, 4);


-- dbo.Subscriptions definition

-- Drop table

-- DROP TABLE dbo.Subscriptions;

CREATE TABLE dbo.Subscriptions (
	Id int IDENTITY(1,1) NOT NULL,
	OrganizationId int NOT NULL,
	PlanId int NOT NULL,
	Status nvarchar(20) COLLATE Modern_Spanish_CI_AS NOT NULL,
	CurrentPeriodStart datetime2 NOT NULL,
	CurrentPeriodEnd datetime2 NOT NULL,
	TrialEndsAt datetime2 NULL,
	PendingPlanId int NULL,
	CancelAtPeriodEnd bit DEFAULT 0 NOT NULL,
	IsComplimentary bit DEFAULT 0 NOT NULL,
	CustomMonthlyPrice decimal(10,2) NULL,
	SuspendedAt datetime2 NULL,
	SuspensionReason nvarchar(20) COLLATE Modern_Spanish_CI_AS NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	UpdatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CardBrand nvarchar(20) COLLATE Modern_Spanish_CI_AS NULL,
	CardLast4 char(4) COLLATE Modern_Spanish_CI_AS NULL,
	CardToken nvarchar(100) COLLATE Modern_Spanish_CI_AS NULL,
	CONSTRAINT PK_Subscriptions PRIMARY KEY (Id),
	CONSTRAINT UQ_Subscriptions_Organization UNIQUE (OrganizationId),
	CONSTRAINT FK_Subscriptions_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_Subscriptions_Plans FOREIGN KEY (PlanId) REFERENCES dbo.Plans(Id),
	CONSTRAINT FK_Subscriptions_PendingPlan FOREIGN KEY (PendingPlanId) REFERENCES dbo.Plans(Id)
);
 CREATE NONCLUSTERED INDEX IX_Subscriptions_Status_PeriodEnd ON dbo.Subscriptions (  Status ASC  , CurrentPeriodEnd ASC  )
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.Subscriptions WITH NOCHECK ADD CONSTRAINT CK_Subscriptions_Status CHECK (([Status]='Cancelled' OR [Status]='Suspended' OR [Status]='PastDue' OR [Status]='Active' OR [Status]='Trial'));
ALTER TABLE dbo.Subscriptions WITH NOCHECK ADD CONSTRAINT CK_Subscriptions_SuspensionReason CHECK (([SuspensionReason] IS NULL OR ([SuspensionReason]='Manual' OR [SuspensionReason]='PaymentFailed' OR [SuspensionReason]='TrialEnded')));
ALTER TABLE dbo.Subscriptions WITH NOCHECK ADD CONSTRAINT CK_Subscriptions_Period CHECK (([CurrentPeriodStart]<[CurrentPeriodEnd]));
ALTER TABLE dbo.Subscriptions WITH NOCHECK ADD CONSTRAINT CK_Subscriptions_CustomPrice CHECK (([CustomMonthlyPrice] IS NULL OR [CustomMonthlyPrice]>=(0) AND [CustomMonthlyPrice]=round([CustomMonthlyPrice],(0))));


-- dbo.SubscriptionEvents definition

-- Drop table

-- DROP TABLE dbo.SubscriptionEvents;

CREATE TABLE dbo.SubscriptionEvents (
	Id int IDENTITY(1,1) NOT NULL,
	SubscriptionId int NOT NULL,
	Kind nvarchar(30) COLLATE Modern_Spanish_CI_AS NOT NULL,
	FromPlanId int NULL,
	ToPlanId int NULL,
	Note nvarchar(200) COLLATE Modern_Spanish_CI_AS NULL,
	CreatedByUserId int NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK_SubscriptionEvents PRIMARY KEY (Id),
	CONSTRAINT FK_SubscriptionEvents_Subscriptions FOREIGN KEY (SubscriptionId) REFERENCES dbo.Subscriptions(Id),
	CONSTRAINT FK_SubscriptionEvents_FromPlan FOREIGN KEY (FromPlanId) REFERENCES dbo.Plans(Id),
	CONSTRAINT FK_SubscriptionEvents_ToPlan FOREIGN KEY (ToPlanId) REFERENCES dbo.Plans(Id),
	CONSTRAINT FK_SubscriptionEvents_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_SubscriptionEvents_Subscription_CreatedAt ON dbo.SubscriptionEvents (  SubscriptionId ASC  , CreatedAt ASC  )
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.SubscriptionEvents WITH NOCHECK ADD CONSTRAINT CK_SubscriptionEvents_Kind CHECK (([Kind]='Cancelled' OR [Kind]='Reactivated' OR [Kind]='Suspended' OR [Kind]='PaymentFailed' OR [Kind]='Renewed' OR [Kind]='TrialEndingNotified' OR [Kind]='TrialExtended' OR [Kind]='PlanScheduled' OR [Kind]='PlanChanged' OR [Kind]='Created'));


-- dbo.SubscriptionInvoices definition

-- Drop table

-- DROP TABLE dbo.SubscriptionInvoices;

CREATE TABLE dbo.SubscriptionInvoices (
	Id int IDENTITY(1,1) NOT NULL,
	SubscriptionId int NOT NULL,
	OrganizationId int NOT NULL,
	Number nvarchar(30) COLLATE Modern_Spanish_CI_AS NOT NULL,
	PlanId int NOT NULL,
	Kind nvarchar(20) COLLATE Modern_Spanish_CI_AS NOT NULL,
	PeriodStart datetime2 NOT NULL,
	PeriodEnd datetime2 NOT NULL,
	Amount decimal(10,2) NOT NULL,
	Currency nvarchar(10) COLLATE Modern_Spanish_CI_AS DEFAULT 'ARS' NOT NULL,
	Status nvarchar(20) COLLATE Modern_Spanish_CI_AS NOT NULL,
	Provider nvarchar(20) COLLATE Modern_Spanish_CI_AS DEFAULT 'Simulated' NOT NULL,
	ProviderPaymentId nvarchar(100) COLLATE Modern_Spanish_CI_AS NULL,
	StatusDetail nvarchar(50) COLLATE Modern_Spanish_CI_AS NULL,
	CardBrand nvarchar(20) COLLATE Modern_Spanish_CI_AS NULL,
	CardLast4 char(4) COLLATE Modern_Spanish_CI_AS NULL,
	AttemptCount int DEFAULT 0 NOT NULL,
	DueAt datetime2 NOT NULL,
	PaidAt datetime2 NULL,
	PaidOutOfBand bit DEFAULT 0 NOT NULL,
	MarkedPaidByUserId int NULL,
	CreatedAt datetime2 DEFAULT sysutcdatetime() NOT NULL,
	CONSTRAINT PK_SubscriptionInvoices PRIMARY KEY (Id),
	CONSTRAINT UQ_SubscriptionInvoices_Number UNIQUE (Number),
	CONSTRAINT FK_SubscriptionInvoices_Subscriptions FOREIGN KEY (SubscriptionId) REFERENCES dbo.Subscriptions(Id),
	CONSTRAINT FK_SubscriptionInvoices_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations(Id),
	CONSTRAINT FK_SubscriptionInvoices_Plans FOREIGN KEY (PlanId) REFERENCES dbo.Plans(Id),
	CONSTRAINT FK_SubscriptionInvoices_Users FOREIGN KEY (MarkedPaidByUserId) REFERENCES dbo.Users(Id)
);
 CREATE NONCLUSTERED INDEX IX_SubscriptionInvoices_Organization_CreatedAt ON dbo.SubscriptionInvoices (  OrganizationId ASC  , CreatedAt ASC  )
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE NONCLUSTERED INDEX IX_SubscriptionInvoices_Status_DueAt ON dbo.SubscriptionInvoices (  Status ASC  , DueAt ASC  )
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE UNIQUE NONCLUSTERED INDEX UX_SubscriptionInvoices_RenewalPerPeriod ON dbo.SubscriptionInvoices (  SubscriptionId ASC  , PeriodStart ASC  )
	 WHERE  ([Kind]='Renewal')
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
 CREATE UNIQUE NONCLUSTERED INDEX UX_SubscriptionInvoices_OnePendingPerSubscription ON dbo.SubscriptionInvoices (  SubscriptionId ASC  )
	 WHERE  ([Status]='Pending')
	 WITH (  PAD_INDEX = OFF ,FILLFACTOR = 100  ,SORT_IN_TEMPDB = OFF , IGNORE_DUP_KEY = OFF , STATISTICS_NORECOMPUTE = OFF , ONLINE = OFF , ALLOW_ROW_LOCKS = ON , ALLOW_PAGE_LOCKS = ON  )
	 ON [PRIMARY ] ;
ALTER TABLE dbo.SubscriptionInvoices WITH NOCHECK ADD CONSTRAINT CK_SubscriptionInvoices_Kind CHECK (([Kind]='Upgrade' OR [Kind]='Renewal' OR [Kind]='Activation'));
ALTER TABLE dbo.SubscriptionInvoices WITH NOCHECK ADD CONSTRAINT CK_SubscriptionInvoices_Status CHECK (([Status]='Void' OR [Status]='Paid' OR [Status]='Pending'));
ALTER TABLE dbo.SubscriptionInvoices WITH NOCHECK ADD CONSTRAINT CK_SubscriptionInvoices_Amount CHECK (([Amount]>=(0)));
ALTER TABLE dbo.SubscriptionInvoices WITH NOCHECK ADD CONSTRAINT CK_SubscriptionInvoices_Period CHECK (([PeriodStart]<[PeriodEnd]));

