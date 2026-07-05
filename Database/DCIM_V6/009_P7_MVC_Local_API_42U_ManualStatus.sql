/*
AMS P7 - MVC Localhost API / 42U / Manual Status
適用：MSSQL2019，斷網可執行。
目的：
1. 後端 API 以同站台 /api/* 方式提供 Swagger/API，不再要求前端跨 7000/7001。
2. 第二層機櫃統一 42U。
3. 新增手動狀態值資料表，允許 AI 自動判定與人工自訂狀態共同存在。
*/

IF OBJECT_ID('dbo.RackManualStatus','U') IS NULL
BEGIN
    CREATE TABLE dbo.RackManualStatus(
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RackManualStatus PRIMARY KEY,
        RackNo NVARCHAR(20) NOT NULL,
        UNo INT NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_RackManualStatus_Status DEFAULT(N'Green'),
        IsManual BIT NOT NULL CONSTRAINT DF_RackManualStatus_IsManual DEFAULT(1),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_RackManualStatus_UpdatedAt DEFAULT(SYSDATETIME()),
        UpdatedBy NVARCHAR(100) NULL
    );
    CREATE INDEX IX_RackManualStatus_RackNo_UNo ON dbo.RackManualStatus(RackNo, UNo);
END
GO

IF OBJECT_ID('dbo.RackServerMerge','U') IS NOT NULL
BEGIN
    DELETE FROM dbo.RackServerMerge WHERE UNo > 42;
END
GO

IF OBJECT_ID('dbo.Servers','U') IS NOT NULL AND COL_LENGTH('dbo.Servers','UNo') IS NOT NULL
BEGIN
    UPDATE dbo.Servers SET UNo = 42 WHERE UNo > 42;
END
GO

IF OBJECT_ID('dbo.Devices','U') IS NOT NULL AND COL_LENGTH('dbo.Devices','UNo') IS NOT NULL
BEGIN
    UPDATE dbo.Devices SET UNo = 42 WHERE UNo > 42;
END
GO
