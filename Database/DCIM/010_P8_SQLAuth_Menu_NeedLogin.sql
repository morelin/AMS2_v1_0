/*
    AMS2 P8 政府標案版升級腳本
    目的：SQL SERVER 驗證、Menu 英文根目錄、needLogin 免登入模式。
    注意：請由 DBA 依正式密碼政策修改 @Password 後執行。
*/
USE [master];
GO

DECLARE @LoginName SYSNAME = N'ams2_app';
DECLARE @Password NVARCHAR(256) = N'請改成正式密碼';

IF NOT EXISTS (SELECT 1 FROM sys.sql_logins WHERE name = @LoginName)
BEGIN
    DECLARE @Sql NVARCHAR(MAX) = N'CREATE LOGIN [' + @LoginName + N'] WITH PASSWORD = N''' + REPLACE(@Password,'''','''''') + N''', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;';
    EXEC(@Sql);
END
GO

USE [IAM_DCIM_V13];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'ams2_app')
BEGIN
    CREATE USER [ams2_app] FOR LOGIN [ams2_app];
END
GO

ALTER ROLE [db_datareader] ADD MEMBER [ams2_app];
ALTER ROLE [db_datawriter] ADD MEMBER [ams2_app];
GO

IF OBJECT_ID('dbo.MenuRole') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.MenuRole WHERE MenuUrl = N'/InfoAsset')
        INSERT INTO dbo.MenuRole(RoleCode, RoleName, MenuText, MenuUrl, ApiUrl, Enabled)
        VALUES(N'ADMIN', N'系統管理者', N'InfoAsset（資訊資產系統）', N'/InfoAsset', N'/api/menu/by-guid', 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MenuRole WHERE MenuUrl = N'/RackOperation')
        INSERT INTO dbo.MenuRole(RoleCode, RoleName, MenuText, MenuUrl, ApiUrl, Enabled)
        VALUES(N'ADMIN', N'系統管理者', N'RackOperation（機房維運系統）', N'/RackOperation', N'/api/rack/list', 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MenuRole WHERE MenuUrl = N'/Workflow')
        INSERT INTO dbo.MenuRole(RoleCode, RoleName, MenuText, MenuUrl, ApiUrl, Enabled)
        VALUES(N'ADMIN', N'系統管理者', N'Workflow（設備進出申請）', N'/Workflow', N'/api/workflow/today', 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.MenuRole WHERE MenuUrl = N'/SystemAdmin')
        INSERT INTO dbo.MenuRole(RoleCode, RoleName, MenuText, MenuUrl, ApiUrl, Enabled)
        VALUES(N'ADMIN', N'系統管理者', N'SystemAdmin（Menu角色權限設定）', N'/SystemAdmin', N'/api/roles/menu-roles', 1);
END
GO
