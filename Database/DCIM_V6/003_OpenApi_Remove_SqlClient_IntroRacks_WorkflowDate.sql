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
