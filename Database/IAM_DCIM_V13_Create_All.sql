IF DB_ID('IAMGateway') IS NULL CREATE DATABASE IAMGateway;
GO

USE IAMGateway;
GO

IF OBJECT_ID('LoginRecord') IS NULL
CREATE TABLE LoginRecord(
    Id INT IDENTITY PRIMARY KEY,
    Account NVARCHAR(100),
    UserName NVARCHAR(100),
    Dept NVARCHAR(100),
    AdPassed BIT,
    CardPassed BIT,
    Success BIT,
    RawResponse NVARCHAR(MAX),
    CreateTime DATETIME DEFAULT GETDATE()
);
GO

IF OBJECT_ID('MenuRole') IS NULL
CREATE TABLE MenuRole(
    Id INT IDENTITY PRIMARY KEY,
    RoleCode NVARCHAR(50),
    RoleName NVARCHAR(100),
    MenuText NVARCHAR(100),
    MenuUrl NVARCHAR(500),
    ApiUrl NVARCHAR(500),
    Enabled BIT DEFAULT 1,
    UpdateTime DATETIME DEFAULT GETDATE()
);
GO

IF OBJECT_ID('UserRoleAssign') IS NULL
CREATE TABLE UserRoleAssign(
    Id INT IDENTITY PRIMARY KEY,
    UserGuid NVARCHAR(80),
    UserName NVARCHAR(100),
    RoleCode NVARCHAR(50),
    Enabled BIT DEFAULT 1,
    UpdateTime DATETIME DEFAULT GETDATE()
);
GO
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
/* DCIM_V6 V2 - Port7000/7001 + 櫃位查詢 + 預約上架狀態欄位 */
IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','applyStatus') IS NULL
        ALTER TABLE dbo.RacksMaster ADD applyStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.RacksMaster','rackColor') IS NULL
        ALTER TABLE dbo.RacksMaster ADD rackColor NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.RacksMaster','reservedApplyNo') IS NULL
        ALTER TABLE dbo.RacksMaster ADD reservedApplyNo NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RacksMaster','reservedApplicant') IS NULL
        ALTER TABLE dbo.RacksMaster ADD reservedApplicant NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.RacksMaster','reservedExpectedInDate') IS NULL
        ALTER TABLE dbo.RacksMaster ADD reservedExpectedInDate DATE NULL;
END
GO

/* 狀態對應：Gray=空櫃可申請；LightBlue=已預約上架；Brown=申請中未上架 */
/* DCIM_V6 V4 內網版更新：
   1. API 專案移除 Microsoft.OpenApi/Swagger，保留 Microsoft.Data.SqlClient。
   2. 前端所有櫃位、系統介紹、排單內容皆透過 DCIM.Api 呼叫 SQL 查詢。
   3. RacksMaster.IntroRacks 依 RackNo 各自儲存第二層系統介紹。
   4. MachineRoomApplyQueue 支援日期查詢與審查狀態簡化顯示。
*/

IF OBJECT_ID('dbo.RacksMaster','U') IS NULL
BEGIN
    CREATE TABLE dbo.RacksMaster(
        RackNo NVARCHAR(20) NOT NULL PRIMARY KEY,
        IntroRacks NVARCHAR(MAX) NULL,
        gisX FLOAT NULL,
        gisY FLOAT NULL,
        mapFloor NVARCHAR(50) NULL,
        applyStatus NVARCHAR(30) NULL,
        rackColor NVARCHAR(30) NULL
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','IntroRacks') IS NULL ALTER TABLE dbo.RacksMaster ADD IntroRacks NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.RacksMaster','gisX') IS NULL ALTER TABLE dbo.RacksMaster ADD gisX FLOAT NULL;
    IF COL_LENGTH('dbo.RacksMaster','gisY') IS NULL ALTER TABLE dbo.RacksMaster ADD gisY FLOAT NULL;
    IF COL_LENGTH('dbo.RacksMaster','mapFloor') IS NULL ALTER TABLE dbo.RacksMaster ADD mapFloor NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RacksMaster','applyStatus') IS NULL ALTER TABLE dbo.RacksMaster ADD applyStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.RacksMaster','rackColor') IS NULL ALTER TABLE dbo.RacksMaster ADD rackColor NVARCHAR(30) NULL;
END
GO

IF OBJECT_ID('dbo.MachineRoomApplyQueue','U') IS NULL
BEGIN
    CREATE TABLE dbo.MachineRoomApplyQueue(
        ApplyNo NVARCHAR(30) NOT NULL PRIMARY KEY,
        RackNo NVARCHAR(20) NOT NULL,
        ApplyDate DATE NOT NULL,
        StepNo INT NOT NULL,
        StepName NVARCHAR(100) NOT NULL,
        Applicant NVARCHAR(100) NULL,
        ReviewStatus NVARCHAR(20) NOT NULL, -- Pending / Rejected / Approved
        Remark NVARCHAR(500) NULL,
        PdfUrl NVARCHAR(300) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.RacksMaster WHERE RackNo=N'A01')
BEGIN
    INSERT INTO dbo.RacksMaster(RackNo,IntroRacks,gisX,gisY,mapFloor,applyStatus,rackColor) VALUES
    (N'A01',N'A01 櫃：核心交換器與機房網路匯聚系統。',7,54,N'IDC-1F',N'已上架',N'Green'),
    (N'B08',N'B08 櫃：非通X室應用伺服器上架區。',56,66,N'IDC-1F',N'已上架',N'Yellow'),
    (N'C16',N'C16 櫃：待維修設備暫存與稽核櫃位。',77,78,N'IDC-1F',N'已上架',N'Red'),
    (N'D03',N'D03 櫃：空櫃，可送出上架申請。',28,40,N'IDC-1F',N'空櫃可申請',N'Gray'),
    (N'E05',N'E05 櫃：已被預約上架，待審核與實體上架。',68,40,N'IDC-1F',N'已預約上架',N'LightBlue');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.MachineRoomApplyQueue WHERE ApplyNo=N'WF-20260601-001')
BEGIN
    INSERT INTO dbo.MachineRoomApplyQueue(ApplyNo,RackNo,ApplyDate,StepNo,StepName,Applicant,ReviewStatus,Remark,PdfUrl,UpdatedAt) VALUES
    (N'WF-20260601-001',N'A01',CAST(GETDATE() AS date),1,N'櫃位審核',N'王小明 / 資訊處-系統維運科',N'Pending',N'等待櫃位管理員審查。',N'/attachments/apply-form-demo.pdf',DATEADD(MINUTE,-8,SYSDATETIME())),
    (N'WF-20260601-002',N'B08',CAST(GETDATE() AS date),2,N'設備進出驗證',N'陳美玲 / 資料中心-機房管理科',N'Rejected',N'設備資產標籤不一致，需補件。',N'/attachments/apply-form-demo.pdf',DATEADD(MINUTE,-18,SYSDATETIME())),
    (N'WF-20260601-003',N'C16',CAST(GETDATE() AS date),3,N'完成盤點與歸檔',N'林志偉 / 資安中心-SOC組',N'Approved',N'流程已通過並歸檔。',N'/attachments/apply-form-demo.pdf',DATEADD(MINUTE,-31,SYSDATETIME()));
END
GO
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
/* 2026-06-12 V6：Excel盤點表 / 登入按鈕管理 / Menu-API-URL 設定 */
IF OBJECT_ID(N'dbo.LoginButtonConfig', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoginButtonConfig(
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ButtonText NVARCHAR(50) NOT NULL DEFAULT N'登入',
        ButtonColor NVARCHAR(20) NOT NULL DEFAULT N'#7dd3fc',
        SuccessText NVARCHAR(50) NOT NULL DEFAULT N'登入通過',
        SuccessColor NVARCHAR(20) NOT NULL DEFAULT N'#22c55e',
        ModifiedBy NVARCHAR(100) NOT NULL DEFAULT N'管理者',
        ClientIp NVARCHAR(64) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
    INSERT INTO dbo.LoginButtonConfig(ButtonText,ButtonColor,SuccessText,SuccessColor,ModifiedBy)
    VALUES(N'登入',N'#7dd3fc',N'登入通過',N'#22c55e',N'管理者');
END
GO

IF OBJECT_ID(N'dbo.[Menu-API-URL]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[Menu-API-URL](
        Id INT IDENTITY(1,1) PRIMARY KEY,
        MenuText NVARCHAR(100) NOT NULL,
        ApiUrl NVARCHAR(500) NOT NULL,
        SortNo INT NOT NULL DEFAULT 1,
        IsEnabled BIT NOT NULL DEFAULT 1,
        ModifiedBy NVARCHAR(100) NOT NULL DEFAULT N'管理者',
        ClientIp NVARCHAR(64) NULL,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
    INSERT INTO dbo.[Menu-API-URL](MenuText,ApiUrl,SortNo) VALUES
    (N'機房機櫃配置平面圖',N'/api/racks',1),
    (N'本日進出機房申請排單',N'/api/workflow/queue',2),
    (N'SysLog Dashboard',N'/api/logs/SysLog',3);
END
GO
IF OBJECT_ID('dbo.DcimMapConfig','U') IS NULL
BEGIN
    CREATE TABLE dbo.DcimMapConfig(
        MapId INT IDENTITY(1,1) PRIMARY KEY,
        MapName NVARCHAR(200) NOT NULL DEFAULT N'機房櫃位2D配置圖',
        ScaleRatio DECIMAL(10,2) NOT NULL DEFAULT 1.00,
        ImagePath NVARCHAR(500) NULL DEFAULT N'/images/room-layout-base.jpg',
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
IF NOT EXISTS (SELECT 1 FROM dbo.DcimMapConfig)
    INSERT INTO dbo.DcimMapConfig(MapName,ScaleRatio,ImagePath) VALUES(N'機房櫃位2D配置圖',1.00,N'/images/room-layout-base.jpg');

IF OBJECT_ID('dbo.DcimRackPosition','U') IS NULL
BEGIN
    CREATE TABLE dbo.DcimRackPosition(
        RackNo NVARCHAR(20) NOT NULL PRIMARY KEY,
        PositionX FLOAT NOT NULL DEFAULT 50,
        PositionY FLOAT NOT NULL DEFAULT 50,
        MapScalePercent FLOAT NULL DEFAULT 100,
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END


-- IAM_DCIM_V13 patch: existing table upgrade
IF OBJECT_ID('dbo.DcimRackPosition','U') IS NOT NULL AND COL_LENGTH('dbo.DcimRackPosition','MapScalePercent') IS NULL
    ALTER TABLE dbo.DcimRackPosition ADD MapScalePercent FLOAT NULL DEFAULT 100;
