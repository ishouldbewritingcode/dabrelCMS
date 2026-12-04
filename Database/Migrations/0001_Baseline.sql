-- Baseline schema for dabrelCMS 2.0.
-- On a database created by the old EF Core migrations these tables already exist,
-- so every CREATE is guarded and this script is a no-op there (0002 then cleans up).
-- On an empty database it builds the schema and inserts the starter site.

IF OBJECT_ID(N'dbo.CMSSites', N'U') IS NULL
CREATE TABLE dbo.CMSSites (
	SiteId          uniqueidentifier NOT NULL CONSTRAINT PK_CMSSites PRIMARY KEY,
	Name            nvarchar(max) NULL,
	Design          nvarchar(max) NULL,
	Title           nvarchar(max) NULL,
	SubTitle        nvarchar(max) NULL,
	Footer1         nvarchar(max) NULL,
	Footer2         nvarchar(max) NULL,
	Footer3         nvarchar(max) NULL,
	Footer4         nvarchar(max) NULL,
	MetaDescription nvarchar(max) NULL,
	MetaImagePath   nvarchar(max) NULL,
	OnAllPages      nvarchar(max) NULL,
	BodyTop         nvarchar(max) NULL,
	BodyBottom      nvarchar(max) NULL,
	ImageFileName   nvarchar(max) NULL,
	Created         datetime2     NOT NULL,
	FaviconUrl      nvarchar(max) NULL
);

IF OBJECT_ID(N'dbo.CMSSiteUrls', N'U') IS NULL
CREATE TABLE dbo.CMSSiteUrls (
	SiteUrlId uniqueidentifier NOT NULL CONSTRAINT PK_CMSSiteUrls PRIMARY KEY,
	SiteId    uniqueidentifier NOT NULL,
	Url       nvarchar(max)    NOT NULL,
	[Primary] bit              NOT NULL
);

IF OBJECT_ID(N'dbo.CMSUsers', N'U') IS NULL
CREATE TABLE dbo.CMSUsers (
	UserId         uniqueidentifier NOT NULL CONSTRAINT PK_CMSUsers PRIMARY KEY,
	SiteId         uniqueidentifier NOT NULL,
	Provider       nvarchar(max) NULL,
	NameIdentifier nvarchar(max) NULL,
	Email          nvarchar(max) NOT NULL,
	Password       nvarchar(max) NOT NULL,
	Salt           int           NOT NULL,
	FirstName      nvarchar(max) NOT NULL,
	LastName       nvarchar(max) NOT NULL,
	Mobile         nvarchar(max) NOT NULL,
	Roles          nvarchar(max) NOT NULL,
	TotpSecret     nvarchar(max) NULL
);

IF OBJECT_ID(N'dbo.CMSFiles', N'U') IS NULL
CREATE TABLE dbo.CMSFiles (
	FileId   uniqueidentifier NOT NULL CONSTRAINT PK_CMSFiles PRIMARY KEY,
	SiteId   uniqueidentifier NOT NULL,
	Filename nvarchar(max) NOT NULL,
	Status   nvarchar(max) NULL,
	Text     nvarchar(max) NULL,
	Tags     nvarchar(max) NULL
);

IF OBJECT_ID(N'dbo.CMSPages', N'U') IS NULL
CREATE TABLE dbo.CMSPages (
	PageId    uniqueidentifier NOT NULL CONSTRAINT PK_CMSPages PRIMARY KEY,
	ParentId  uniqueidentifier NULL,
	Sort      int              NOT NULL,
	SiteId    uniqueidentifier NOT NULL,
	isOn      bit              NOT NULL,
	isPrivate bit              NOT NULL,
	isHidden  bit              NOT NULL,
	Shortcut  nvarchar(max) NULL,
	Tags      nvarchar(max) NULL,
	NavTitle  nvarchar(max) NULL,
	Title     nvarchar(max) NULL,
	Summary   nvarchar(max) NULL,
	HeroImage nvarchar(max) NULL
);

IF OBJECT_ID(N'dbo.CMSBlocks', N'U') IS NULL
CREATE TABLE dbo.CMSBlocks (
	BlockId   uniqueidentifier NOT NULL CONSTRAINT PK_CMSBlocks PRIMARY KEY,
	SiteId    uniqueidentifier NOT NULL,
	BlockType nvarchar(max) NULL,
	Status    nvarchar(max) NULL,
	Title1    nvarchar(max) NULL,
	Title2    nvarchar(max) NULL,
	Data      nvarchar(max) NULL,
	Tags      nvarchar(max) NULL
);

IF OBJECT_ID(N'dbo.CMSPageBlocks', N'U') IS NULL
CREATE TABLE dbo.CMSPageBlocks (
	PageBlockID uniqueidentifier NOT NULL CONSTRAINT PK_CMSPageBlocks PRIMARY KEY,
	Sort        int              NOT NULL,
	PageId      uniqueidentifier NOT NULL,
	BlockId     uniqueidentifier NOT NULL,
	Position    nvarchar(max) NULL,
	AltTitle    nvarchar(max) NULL,
	AltSubtitle nvarchar(max) NULL
);

IF OBJECT_ID(N'dbo.CMSItems', N'U') IS NULL
CREATE TABLE dbo.CMSItems (
	ItemId   uniqueidentifier NOT NULL CONSTRAINT PK_CMSItems PRIMARY KEY,
	BlockId  uniqueidentifier NOT NULL,
	Sort     int              NOT NULL,
	ItemType nvarchar(max) NULL,
	Status   nvarchar(max) NULL,
	Position nvarchar(max) NULL,
	Start    datetime2     NULL,
	[End]    datetime2     NULL,
	Shortcut nvarchar(max) NULL,
	Title1   nvarchar(max) NULL,
	Title2   nvarchar(max) NULL,
	Data     nvarchar(max) NULL,
	Tags     nvarchar(max) NULL
);

-- Starter site for a brand-new install (same seed the EF model used).
IF NOT EXISTS (SELECT 1 FROM dbo.CMSSites)
BEGIN
	INSERT dbo.CMSSites (SiteId, Name, Design, Title, SubTitle, Footer1, Footer2, Footer3, Footer4,
		MetaDescription, MetaImagePath, OnAllPages, BodyTop, BodyBottom, ImageFileName, Created, FaviconUrl)
	VALUES ('00000000-0000-7000-8000-000000000001', N'test', N'mountain', N'title', N'subtitle', N'footer 1', N'', N'', N'',
		N'Description', N'', N'', N'', N'', N'', '2025-01-01T00:01:00', N'');

	INSERT dbo.CMSSiteUrls (SiteUrlId, SiteId, Url, [Primary])
	VALUES ('00000000-0000-7000-8000-000000000002', '00000000-0000-7000-8000-000000000001', N'localhost', 1);

	INSERT dbo.CMSUsers (UserId, SiteId, Provider, NameIdentifier, Email, Password, Salt, FirstName, LastName, Mobile, Roles, TotpSecret)
	VALUES ('00000000-0000-7000-8000-000000000003', '00000000-0000-7000-8000-000000000001', N'Cookies', N'', N'test@dabrel.com', N'test', 0,
		N'test', N'user', N'', N'admin', NULL);

	INSERT dbo.CMSPages (PageId, ParentId, Sort, SiteId, isOn, isPrivate, isHidden, Shortcut, Tags, NavTitle, Title, Summary, HeroImage)
	VALUES ('00000000-0000-7000-8000-000000000004', NULL, 1, '00000000-0000-7000-8000-000000000001', 1, 0, 0, N'', N'home', N'Home',
		N'Welcome', N'Page summary goes here', N'');
END
