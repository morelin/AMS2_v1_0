// AMS2 政府標案版：前端 JavaScript 採同站台 /api/* 呼叫，避免 IIS 發佈後跨 Port 失敗。
// 登入頁邏輯：支援 MFA 模式與 sysconfig.json needLogin=false 免登入模式。

document.addEventListener("DOMContentLoaded", async () => {
    const config = window.AMS_SYS_CONFIG || {};

    if (config.needLogin === false) {
        currentUser = {
            userGuid: config.defaultUserGuid || "9B35C0AE-DEMO-4711-ABCD-USER0001",
            cName: config.defaultUserName || "林美麗",
            dept: config.defaultDept || "資訊室"
        };

        await showNavbar();
    }
});

let currentUser =
    {
        userGuid: "",
        cName: "",
        dept: ""
    };

function markStepOk(stepNo) {
    document
        .getElementById(`step${stepNo}`)
        .classList
        .add("ok");
}

function setStatusBox(
    elementId,
    passed,
    text) {
    const element =
        document.getElementById(elementId);

    element.innerText =
        text;

    element.className =
        passed
            ? "status-ok mt-2"
            : "status-fail mt-2";
}

async function login() {
    for (let index = 1; index <= 4; index++) {
        document
            .getElementById(`step${index}`)
            .classList
            .remove("ok");
    }

    markStepOk(1);

    const result =
        await postJson(
            `${IAM_API_BASE_URL}/api/authstage-stage1-stage2-stage3`,
            {
                sourceSystem: "Frontend",
                account: document.getElementById("account").value,
                password: document.getElementById("password").value,
                cardPassword: document.getElementById("cardPassword").value
            });

    if (result.adPassed ?? result.AdPassed) {
        markStepOk(2);
    }

    if (result.cardPassed ?? result.CardPassed) {
        markStepOk(3);
    }

    if (result.success ?? result.Success) {
        markStepOk(4);
    }

    currentUser =
        {
            userGuid: result.userGuid ?? result.UserGuid,
            cName: result.cName ?? result.CName,
            dept: result.dept ?? result.Dept
        };

    setStatusBox(
        "adResult",
        result.adPassed ?? result.AdPassed,
        result.adStatusText ?? result.AdStatusText);

    setStatusBox(
        "cardResult",
        result.cardPassed ?? result.CardPassed,
        result.cardStatusText ?? result.CardStatusText);

    document.getElementById("resultWindow").innerText =
        JSON.stringify(
            result,
            null,
            2);

    if (result.success ?? result.Success) {
        document.getElementById("loginButton").innerText =
            "登入通過";

        document.getElementById("loginButton").style.backgroundColor =
            "#198754";

        document.getElementById("loginButton").style.color =
            "#ffffff";

        await showNavbar();
    }
}

async function showNavbar() {
    const result =
        await getJson(
            `${IAM_API_BASE_URL}/api/menu/by-guid?guid=${encodeURIComponent(currentUser.userGuid)}`);

    const menus =
        result.menus ?? result.Menus;

    let html =
        "";

    menus.forEach(
        menu => {
            html += `
                <li class="nav-item dropdown">
                    <a class="nav-link" href="#">
                        ${menu.title ?? menu.Title}
                    </a>
                    <ul class="dropdown-menu">`;

            const items =
                menu.items ?? menu.Items;

            items.forEach(
                item => {
                    const name =
                        item.name ?? item.Name;

                    const url =
                        item.url ?? item.Url;

                    const action =
                        item.jsAction ?? item.JsAction;

                    if (action) {
                        html += `
                            <li>
                                <a class="dropdown-item" href="#" onclick="${action}">
                                    ${name}
                                </a>
                            </li>`;
                    }
                    else {
                        html += `
                            <li>
                                <a class="dropdown-item" href="${url}">
                                    ${name}
                                </a>
                            </li>`;
                    }
                });

            html += `
                    </ul>
                </li>`;
        });

    document.getElementById("menuBar").innerHTML =
        html;

    document.getElementById("loginUserBox").innerHTML =
        `${currentUser.dept} / ${currentUser.cName}
         <button class="btn btn-success ms-2" onclick="openOrgModal()">組織圖</button>`;

    document.getElementById("topNavbar").style.display =
        "flex";
}

async function openOrgModal() {
    const modal =
        document.getElementById("orgModal");

    const area =
        document.getElementById("orgChartArea");

    modal.style.display =
        "block";

    const result =
        await getJson(
            `${IAM_API_BASE_URL}/api/org/getAllDepJobTitle`);

    const units =
        result.depUnits ?? result.DepUnits;

    const employees =
        result.employees ?? result.Employees;

    let html =
        "";

    units.forEach(
        unit => {
            html += `
                <div class="org-node">
                    ${unit.depName ?? unit.DepName}
                </div>
                →`;
        });

    employees.forEach(
        employee => {
            const userGuid =
                employee.userGuid ?? employee.UserGuid;

            const isLoginUser =
                userGuid === currentUser.userGuid;

            html += `
                <div class="org-node ${isLoginUser ? "org-highlight" : ""}">
                    ${employee.userName ?? employee.UserName}
                    <br />
                    ${employee.jobTitle ?? employee.JobTitle}
                </div>`;
        });

    area.innerHTML =
        html;
}

function closeOrgModal() {
    document.getElementById("orgModal").style.display =
        "none";
}
