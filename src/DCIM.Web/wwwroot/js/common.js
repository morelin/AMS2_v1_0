// AMS2 政府標案版：前端 JavaScript 採同站台 /api/* 呼叫，避免 IIS 發佈後跨 Port 失敗。
// 共用 API 工具：本系統採 MVC 與 API 同站台相對路徑，不再綁定 localhost:固定 Port。
const IAM_API_BASE_URL = "";

// GET JSON：統一處理後端 API 回傳格式。
async function getJson(url) {
    const response = await fetch(url);
    return await response.json();
}

// POST JSON：統一送出 UTF-8 JSON，供 MFA、Menu、DCIM 等模組使用。
async function postJson(url, body) {
    const response = await fetch(
        url,
        {
            method: "POST",
            headers: {
                "Content-Type": "application/json; charset=utf-8"
            },
            body: JSON.stringify(body)
        });

    return await response.json();
}

// DELETE JSON：供後台管理刪除資料使用。
async function deleteJson(url) {
    const response = await fetch(
        url,
        {
            method: "DELETE"
        });

    return await response.json();
}
