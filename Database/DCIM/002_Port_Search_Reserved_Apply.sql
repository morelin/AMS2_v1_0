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
