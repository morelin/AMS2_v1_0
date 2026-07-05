IF OBJECT_ID(N'dbo.DcimRackPosition', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DcimRackPosition
    (
        RackNo      NVARCHAR(20)  NOT NULL CONSTRAINT PK_DcimRackPosition PRIMARY KEY,
        PositionX   DECIMAL(8,2)  NOT NULL,
        PositionY   DECIMAL(8,2)  NOT NULL,
        UpdatedAt   DATETIME2(0)  NOT NULL CONSTRAINT DF_DcimRackPosition_UpdatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO


-- 第二層：系統介紹，儲存於 RacksMaster.sysInfo
IF OBJECT_ID('dbo.RacksMaster','U') IS NULL
BEGIN
    CREATE TABLE dbo.RacksMaster(
        RackNo NVARCHAR(20) NOT NULL PRIMARY KEY,
        RackName NVARCHAR(100) NULL,
        sysInfo NVARCHAR(MAX) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
ELSE IF COL_LENGTH('dbo.RacksMaster','sysInfo') IS NULL
BEGIN
    ALTER TABLE dbo.RacksMaster ADD sysInfo NVARCHAR(MAX) NULL;
END
