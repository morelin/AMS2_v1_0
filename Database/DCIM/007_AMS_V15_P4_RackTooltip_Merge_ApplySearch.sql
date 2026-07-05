/* AMS_V15_P4：第一層多行提示、保管人、45U合併、申請單查詢欄位升級（MSSQL2019） */
IF OBJECT_ID('dbo.RacksMaster','U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RacksMaster','RackOwner') IS NULL
        ALTER TABLE dbo.RacksMaster ADD RackOwner NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.RacksMaster','IntroRacks') IS NULL
        ALTER TABLE dbo.RacksMaster ADD IntroRacks NVARCHAR(MAX) NULL;
END
GO

IF OBJECT_ID('dbo.RackServerMerge','U') IS NULL
BEGIN
    CREATE TABLE dbo.RackServerMerge(
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        RackNo NVARCHAR(20) NOT NULL,
        UNo INT NOT NULL,
        IsMerged BIT NOT NULL CONSTRAINT DF_RackServerMerge_IsMerged DEFAULT(0),
        MergeMasterU INT NULL,
        MergeGroupId NVARCHAR(50) NULL,
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_RackServerMerge_UpdatedAt DEFAULT(SYSDATETIME())
    );
    CREATE INDEX IX_RackServerMerge_RackNo ON dbo.RackServerMerge(RackNo, UNo);
END
GO

IF OBJECT_ID('dbo.MachineRoomApplyQueue','U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.MachineRoomApplyQueue','Custodian') IS NULL
        ALTER TABLE dbo.MachineRoomApplyQueue ADD Custodian NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.MachineRoomApplyQueue','DeviceName') IS NULL
        ALTER TABLE dbo.MachineRoomApplyQueue ADD DeviceName NVARCHAR(200) NULL;
    IF COL_LENGTH('dbo.MachineRoomApplyQueue','ApplyDate') IS NULL
        ALTER TABLE dbo.MachineRoomApplyQueue ADD ApplyDate DATE NULL;
END
GO
