AMS P7 修改說明

基礎來源：AMS_V15_P4_DCIM_STANDALONE_FIX.zip

修正項目：
1. 資訊資產系統與機房維運系統前端改用 MVC Localhost API：同一 IIS 站台相對路徑 /api/*。
   - MFA 登入改呼叫 /api/authstage-stage1-stage2-stage3。
   - 同時保留 /api/authstage/verify-stage2-stage3 與 /api/Stage1-Stage2-Stage3。
   - IIS 網域 https://ims2.mnd.mil.tw/ 發佈後，不需再跨 Port 7000/7001。
2. DCIM 第一層所有機櫃方格寬度、高度各減少 1/3。
3. DCIM 第一層狀態 Yellow 不閃爍，黃色改淺黃色；Green 改淺綠色。
4. DCIM 第二層機櫃統一為 42U。
5. DCIM 第二層機櫃櫃位圖固定在最左側，設備狀態與 BOM 顯示在右側。
6. DCIM 第二層新增「設定狀態值」按鈕。
   - 可逐 U 位勾選「手動」。
   - 勾選手動時，以手動狀態值覆蓋 AI 自動判定。
   - 取消手動時恢復 AI 自動判定。
   - 儲存後立即更新狀態與底色。
   - 儲存於 dbo.RackManualStatus；無資料庫時可離線用 App_Data / localStorage 暫存。

建議執行 SQL：
Database/DCIM/009_P7_MVC_Local_API_42U_ManualStatus.sql

IIS 發佈建議：
- 將整套專案發佈在同一 IIS Application。
- 首頁：https://ims2.mnd.mil.tw/
- Swagger：https://ims2.mnd.mil.tw/swagger
- API：https://ims2.mnd.mil.tw/api/*
- 不要在前端 JS 寫死 https://localhost:7000 或 https://localhost:7001。
