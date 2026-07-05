/* 004_Search_AuditLog.sql
   需求：機櫃/伺服器異動前後對照、異動人員、異動日期時間、執行IP。
   可重複執行。
*/
IF OBJECT_ID('dbo.RackAuditLog','U') IS NULL
BEGIN
    CREATE TABLE dbo.RackAuditLog(
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        ObjectType NVARCHAR(50) NOT NULL,      -- Rack / RackPosition / Server
        ObjectId NVARCHAR(100) NOT NULL,       -- RackNo 或 AssetNo/HID
        BeforeState NVARCHAR(MAX) NULL,        -- 異動前狀態 JSON
        AfterState NVARCHAR(MAX) NULL,         -- 異動後狀態 JSON
        ModifiedBy NVARCHAR(100) NULL,         -- 異動人員姓名/帳號
        ModifiedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        ClientIp NVARCHAR(64) NULL             -- 執行IP
    );
END
GO

IF OBJECT_ID('dbo.Servers','U') IS NULL
BEGIN
    CREATE TABLE dbo.Servers(
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        RackNo NVARCHAR(20) NOT NULL,
        UNo INT NOT NULL,
        Hid NVARCHAR(100) NOT NULL,
        AssetNo NVARCHAR(100) NOT NULL,
        DeviceName NVARCHAR(200) NULL,
        OwnerDepartment NVARCHAR(100) NULL,
        Custodian NVARCHAR(100) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

IF NOT EXISTS(SELECT 1 FROM dbo.Servers WHERE AssetNo=N'HID-A01-U01')
BEGIN
    INSERT INTO dbo.Servers(RackNo, UNo, Hid, AssetNo, DeviceName, OwnerDepartment, Custodian)
    VALUES(N'A01', 1, N'HID-A01-U01', N'HID-A01-U01', N'A01-U01 應用伺服器', N'資料中心-基礎設施科', N'王小明');
END
GO

IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','IntroRacks') IS NULL
        ALTER TABLE dbo.RacksMaster ADD IntroRacks NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.RacksMaster','gisX') IS NULL
        ALTER TABLE dbo.RacksMaster ADD gisX FLOAT NULL;
    IF COL_LENGTH('dbo.RacksMaster','gisY') IS NULL
        ALTER TABLE dbo.RacksMaster ADD gisY FLOAT NULL;
END
GO
