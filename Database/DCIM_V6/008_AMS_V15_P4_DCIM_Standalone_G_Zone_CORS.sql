/*
AMS_V15_P4_DCIM_Standalone_G_Zone_CORS.sql
用途：P4 後續修正：新增 G 區標準機櫃資料、支援機房維運獨立方案與 MFA API 跨域修正。
適用：MSSQL 2019，可重複執行。
*/

IF OBJECT_ID(N'dbo.RacksMaster', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','Zone') IS NULL ALTER TABLE dbo.RacksMaster ADD Zone nvarchar(10) NULL;
    IF COL_LENGTH('dbo.RacksMaster','Purpose') IS NULL ALTER TABLE dbo.RacksMaster ADD Purpose nvarchar(200) NULL;
    IF COL_LENGTH('dbo.RacksMaster','Status') IS NULL ALTER TABLE dbo.RacksMaster ADD Status nvarchar(30) NULL;
    IF COL_LENGTH('dbo.RacksMaster','IntroRacks') IS NULL ALTER TABLE dbo.RacksMaster ADD IntroRacks nvarchar(max) NULL;
    IF COL_LENGTH('dbo.RacksMaster','RackOwner') IS NULL ALTER TABLE dbo.RacksMaster ADD RackOwner nvarchar(100) NULL;
    IF COL_LENGTH('dbo.RacksMaster','X') IS NULL ALTER TABLE dbo.RacksMaster ADD X float NULL;
    IF COL_LENGTH('dbo.RacksMaster','Y') IS NULL ALTER TABLE dbo.RacksMaster ADD Y float NULL;

    DECLARE @i int = 1;
    WHILE @i <= 12
    BEGIN
        DECLARE @rackNo nvarchar(20) = CONCAT(N'G', RIGHT(CONCAT('00', @i), 2));
        IF NOT EXISTS (SELECT 1 FROM dbo.RacksMaster WHERE RackNo = @rackNo)
        BEGIN
            INSERT INTO dbo.RacksMaster (RackNo, Zone, Purpose, Status, IntroRacks, RackOwner, X, Y)
            VALUES (@rackNo, N'G', N'機房維運緩衝區 / 待分配櫃位', N'Green', N'G區機房維運緩衝區', N'管理者', 8 + ((@i - 1) * 7), 78);
        END
        SET @i += 1;
    END
END
GO
