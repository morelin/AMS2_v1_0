AMS2 P8 修正版說明

1. 資料庫連線字串改為 SQL SERVER 驗證：
   appsettings.json / appsettings.Release.json
   Server=localhost;Database=IAM_DCIM_V13;User ID=ams2_app;Password=請改成正式密碼;TrustServerCertificate=True;MultipleActiveResultSets=True;

2. Menu 英文功能名稱對應根目錄 URL：
   InfoAsset       -> /InfoAsset
   RackOperation   -> /RackOperation
   Workflow        -> /Workflow
   SystemAdmin     -> /SystemAdmin
   LoginAudit      -> /LoginAudit
   SwaggerAPI      -> /SwaggerAPI

3. MVC 架構維持：
   Controllers：MVC 頁面與 API Controller
   Views：Razor 畫面
   Services：商業邏輯與 MSSQL 存取
   Models：DTO / ViewModel
   wwwroot：js/css/lib 本機化靜態檔案

4. sysconfig.json 新增 needLogin：
   "needLogin": false 時，首頁不需 MFA 登入即可顯示 MenuBar 並使用功能。
   "needLogin": true 時，維持 MFA 登入流程。

5. SQL 升級腳本：
   Database/DCIM/010_P8_SQLAuth_Menu_NeedLogin.sql
