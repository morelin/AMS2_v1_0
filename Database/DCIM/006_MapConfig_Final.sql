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
