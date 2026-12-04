-- Removes the leftovers from EF Core (shadow FK columns that were always NULL, and the
-- migrations history table), repairs data that would violate real foreign keys, then
-- adds those foreign keys plus indexes on the columns the stored procedures filter by.

-- 1. EF shadow navigation columns: drop their FK, index, then the column.
IF OBJECT_ID(N'dbo.FK_CMSItems_CMSBlocks_CMSBlockBlockId', N'F') IS NOT NULL
	ALTER TABLE dbo.CMSItems DROP CONSTRAINT FK_CMSItems_CMSBlocks_CMSBlockBlockId;
IF INDEXPROPERTY(OBJECT_ID(N'dbo.CMSItems'), N'IX_CMSItems_CMSBlockBlockId', N'IndexID') IS NOT NULL
	DROP INDEX IX_CMSItems_CMSBlockBlockId ON dbo.CMSItems;
IF COL_LENGTH(N'dbo.CMSItems', N'CMSBlockBlockId') IS NOT NULL
	ALTER TABLE dbo.CMSItems DROP COLUMN CMSBlockBlockId;

IF OBJECT_ID(N'dbo.FK_CMSPages_CMSSites_CMSSiteSiteId', N'F') IS NOT NULL
	ALTER TABLE dbo.CMSPages DROP CONSTRAINT FK_CMSPages_CMSSites_CMSSiteSiteId;
IF INDEXPROPERTY(OBJECT_ID(N'dbo.CMSPages'), N'IX_CMSPages_CMSSiteSiteId', N'IndexID') IS NOT NULL
	DROP INDEX IX_CMSPages_CMSSiteSiteId ON dbo.CMSPages;
IF COL_LENGTH(N'dbo.CMSPages', N'CMSSiteSiteId') IS NOT NULL
	ALTER TABLE dbo.CMSPages DROP COLUMN CMSSiteSiteId;

IF OBJECT_ID(N'dbo.FK_CMSSiteUrls_CMSSites_CMSSiteSiteId', N'F') IS NOT NULL
	ALTER TABLE dbo.CMSSiteUrls DROP CONSTRAINT FK_CMSSiteUrls_CMSSites_CMSSiteSiteId;
IF INDEXPROPERTY(OBJECT_ID(N'dbo.CMSSiteUrls'), N'IX_CMSSiteUrls_CMSSiteSiteId', N'IndexID') IS NOT NULL
	DROP INDEX IX_CMSSiteUrls_CMSSiteSiteId ON dbo.CMSSiteUrls;
IF COL_LENGTH(N'dbo.CMSSiteUrls', N'CMSSiteSiteId') IS NOT NULL
	ALTER TABLE dbo.CMSSiteUrls DROP COLUMN CMSSiteSiteId;

IF OBJECT_ID(N'dbo.FK_CMSPageBlocks_CMSPages_CMSPagePageId', N'F') IS NOT NULL
	ALTER TABLE dbo.CMSPageBlocks DROP CONSTRAINT FK_CMSPageBlocks_CMSPages_CMSPagePageId;
IF INDEXPROPERTY(OBJECT_ID(N'dbo.CMSPageBlocks'), N'IX_CMSPageBlocks_CMSPagePageId', N'IndexID') IS NOT NULL
	DROP INDEX IX_CMSPageBlocks_CMSPagePageId ON dbo.CMSPageBlocks;
IF COL_LENGTH(N'dbo.CMSPageBlocks', N'CMSPagePageId') IS NOT NULL
	ALTER TABLE dbo.CMSPageBlocks DROP COLUMN CMSPagePageId;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
	DROP TABLE dbo.__EFMigrationsHistory;

-- 2. Data repair.
-- Blocks created before 2.0 were saved without a SiteId; take it from the page they sit on.
UPDATE b SET SiteId = p.SiteId
FROM dbo.CMSBlocks b
CROSS APPLY (SELECT TOP 1 pg.SiteId
             FROM dbo.CMSPageBlocks pb
             JOIN dbo.CMSPages pg ON pg.PageId = pb.PageId
             WHERE pb.BlockId = b.BlockId) p
WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSSites s WHERE s.SiteId = b.SiteId);

-- Rows pointing at parents that no longer exist (never shown anywhere).
DELETE pb FROM dbo.CMSPageBlocks pb
WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSPages p  WHERE p.PageId  = pb.PageId)
   OR NOT EXISTS (SELECT 1 FROM dbo.CMSBlocks b WHERE b.BlockId = pb.BlockId);

-- Blocks with no site that are on no page cannot be reached from the admin UI.
DELETE i FROM dbo.CMSItems i
WHERE i.BlockId IN (SELECT b.BlockId FROM dbo.CMSBlocks b
                    WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSSites s WHERE s.SiteId = b.SiteId));
DELETE b FROM dbo.CMSBlocks b
WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSSites s WHERE s.SiteId = b.SiteId);

DELETE i FROM dbo.CMSItems i
WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSBlocks b WHERE b.BlockId = i.BlockId);

-- 3. Real foreign keys and supporting indexes.
ALTER TABLE dbo.CMSSiteUrls   ADD CONSTRAINT FK_CMSSiteUrls_CMSSites   FOREIGN KEY (SiteId)  REFERENCES dbo.CMSSites (SiteId);
ALTER TABLE dbo.CMSUsers      ADD CONSTRAINT FK_CMSUsers_CMSSites      FOREIGN KEY (SiteId)  REFERENCES dbo.CMSSites (SiteId);
ALTER TABLE dbo.CMSFiles      ADD CONSTRAINT FK_CMSFiles_CMSSites      FOREIGN KEY (SiteId)  REFERENCES dbo.CMSSites (SiteId);
ALTER TABLE dbo.CMSPages      ADD CONSTRAINT FK_CMSPages_CMSSites      FOREIGN KEY (SiteId)  REFERENCES dbo.CMSSites (SiteId);
ALTER TABLE dbo.CMSBlocks     ADD CONSTRAINT FK_CMSBlocks_CMSSites     FOREIGN KEY (SiteId)  REFERENCES dbo.CMSSites (SiteId);
ALTER TABLE dbo.CMSPageBlocks ADD CONSTRAINT FK_CMSPageBlocks_CMSPages  FOREIGN KEY (PageId)  REFERENCES dbo.CMSPages (PageId);
ALTER TABLE dbo.CMSPageBlocks ADD CONSTRAINT FK_CMSPageBlocks_CMSBlocks FOREIGN KEY (BlockId) REFERENCES dbo.CMSBlocks (BlockId);
ALTER TABLE dbo.CMSItems      ADD CONSTRAINT FK_CMSItems_CMSBlocks     FOREIGN KEY (BlockId) REFERENCES dbo.CMSBlocks (BlockId);

CREATE INDEX IX_CMSSiteUrls_SiteId    ON dbo.CMSSiteUrls (SiteId);
CREATE INDEX IX_CMSUsers_SiteId       ON dbo.CMSUsers (SiteId);
CREATE INDEX IX_CMSFiles_SiteId       ON dbo.CMSFiles (SiteId);
CREATE INDEX IX_CMSPages_SiteId       ON dbo.CMSPages (SiteId);
CREATE INDEX IX_CMSBlocks_SiteId      ON dbo.CMSBlocks (SiteId);
CREATE INDEX IX_CMSPageBlocks_PageId  ON dbo.CMSPageBlocks (PageId, Sort);
CREATE INDEX IX_CMSPageBlocks_BlockId ON dbo.CMSPageBlocks (BlockId);
CREATE INDEX IX_CMSItems_BlockId      ON dbo.CMSItems (BlockId);
