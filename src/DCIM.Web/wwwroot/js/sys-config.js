// AMS2 政府標案版：前端 JavaScript 採同站台 /api/* 呼叫，避免 IIS 發佈後跨 Port 失敗。
async function loadSysConfig() {
    const result = await getJson(`${IAM_API_BASE_URL}/api/sysconfig`);
    for (const key of ["SystemUrl", "LoginLogPath", "AdApiUrl", "SmartCardApiUrl"]) {
        const element = document.getElementById(key);
        if (element) element.value = result[key.charAt(0).toLowerCase() + key.slice(1)] ?? result[key] ?? "";
    }
    document.getElementById("sysConfigResult").innerText = JSON.stringify(result, null, 2);
}

async function saveSysConfig() {
    const payload = {
        SystemUrl: document.getElementById("SystemUrl").value,
        LoginLogPath: document.getElementById("LoginLogPath").value,
        AdApiUrl: document.getElementById("AdApiUrl").value,
        SmartCardApiUrl: document.getElementById("SmartCardApiUrl").value
    };
    const result = await postJson(`${IAM_API_BASE_URL}/api/sysconfig`, payload);
    document.getElementById("sysConfigResult").innerText = JSON.stringify(result, null, 2);
    alert("設定檔已儲存。若修改 SystemUrl，請重新啟動專案或 IIS Application Pool 後生效。");
}

window.addEventListener("DOMContentLoaded", loadSysConfig);
