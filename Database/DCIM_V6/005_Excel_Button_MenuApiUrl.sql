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
