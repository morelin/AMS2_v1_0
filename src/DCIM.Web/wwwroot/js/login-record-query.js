// AMS2 政府標案版：前端 JavaScript 採同站台 /api/* 呼叫，避免 IIS 發佈後跨 Port 失敗。
let loginQueryPage = 1;
let loginQueryPageSize = 15;

async function queryLoginRecords(page = 1) {
    loginQueryPage = page <= 0 ? 1 : page;
    loginQueryPageSize = Number(document.getElementById("pageSize")?.value || 15);

    const userName =
        document.getElementById("queryUserName").value || "";

    const loginDate =
        document.getElementById("queryDate").value || "";

    const result =
        await getJson(
            `${IAM_API_BASE_URL}/api/logins/query?userName=${encodeURIComponent(userName)}&loginDate=${encodeURIComponent(loginDate)}&page=${loginQueryPage}&pageSize=${loginQueryPageSize}`);

    const rows =
        result.rows ?? result.Rows ?? [];

    const body =
        document.getElementById("loginRows");

    body.innerHTML =
        "";

    rows.forEach(
        row => {
            body.innerHTML += `
                <tr>
                    <td>${row.id ?? row.Id}</td>
                    <td>${row.account ?? row.Account}</td>
                    <td>${row.userName ?? row.UserName}</td>
                    <td>${row.dept ?? row.Dept}</td>
                    <td>${row.adPassed ?? row.AdPassed}</td>
                    <td>${row.cardPassed ?? row.CardPassed}</td>
                    <td>${row.success ?? row.Success}</td>
                    <td>${row.createTime ?? row.CreateTime}</td>
                    <td>${row.rawResponse ?? row.RawResponse}</td>
                </tr>`;
        });

    const totalCount = result.totalCount ?? result.TotalCount ?? 0;
    const totalPages = result.totalPages ?? result.TotalPages ?? 0;
    const info = document.getElementById("pageInfo");
    if (info) {
        info.innerText = `第 ${loginQueryPage} / ${totalPages || 1} 頁，共 ${totalCount} 筆`;
    }
}

function prevLoginPage() {
    if (loginQueryPage <= 1) return;
    queryLoginRecords(loginQueryPage - 1);
}

function nextLoginPage() {
    queryLoginRecords(loginQueryPage + 1);
}

window.addEventListener("DOMContentLoaded", () => queryLoginRecords(1));
