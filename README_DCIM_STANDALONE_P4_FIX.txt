AMS_V15_P4_DCIM_STANDALONE_FIX

一、方案說明
1. 已將「機房維運系統」整理為獨立方案：DCIM.sln。
2. 專案位置：src\DCIM.Web\DCIM.Web.csproj。
3. 保留原 P4 可離線執行、VS2022 開啟、MSSQL2019 存取方式。
4. 保留首頁 MFA 驗證 API，以修正 /api/Stage1-Stage2-Stage3 跨域與相容路由問題。

二、本版修改
1. 第一層新增 G 區：A/B/C/D/E/F/G/H 全區皆會產生標準 12 櫃。
2. 第一層區域框線改為 SVG 虛線多邊形：
   - 每一區獨立顯示 --<A>--、--<G>-- 等區號。
   - 可直接拖曳整個區域虛線框移動。
   - 可拖曳各角點形成不特定多邊形。
   - 可按「儲存區域框線」保存於瀏覽器 LocalStorage，斷網可用。
   - 可按「重設區域框線」回復依機櫃座標自動計算。
3. MFA API 跨域修正：
   - Program.cs 新增 CORS Policy：AmsDcimCors。
   - 允許 http/https localhost:7000、localhost:7001、127.0.0.1:7000、127.0.0.1:7001。
   - AuthStageController 新增相容路由 /api/Stage1-Stage2-Stage3。
   - 同時支援原路由 /api/authstage/verify-stage2-stage3。
4. 新增 MSSQL 升級腳本：
   Database\DCIM\008_AMS_V15_P4_DCIM_Standalone_G_Zone_CORS.sql

三、建議執行
1. VS2022 開啟 DCIM.sln。
2. 確認 appsettings.json ConnectionStrings:DefaultConnection 指向 MSSQL2019。
3. 若資料庫已有 RacksMaster，可執行 008 SQL 補 G01~G12。
4. 啟動後開啟 /DCIM。
5. 首頁 MFA 若前後端分 port 執行，請使用 localhost/127.0.0.1 的 7000/7001。
