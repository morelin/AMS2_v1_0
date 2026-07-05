// AMS2 政府標案版：前端 JavaScript 採同站台 /api/* 呼叫，避免 IIS 發佈後跨 Port 失敗。
async function loadAll() {
    await loadMenuRoles();
    await loadUserRoleAssigns();
}

async function loadMenuRoles() {
    const result =
        await getJson(
            `${IAM_API_BASE_URL}/api/roles/menu-roles`);

    const rows =
        result.rows ?? result.Rows;

    const body =
        document.getElementById("menuRoleRows");

    body.innerHTML =
        "";

    rows.forEach(
        row => {
            const id =
                row.id ?? row.Id;

            body.innerHTML += `
                <tr>
                    <td>${id}</td>
                    <td>${row.roleCode ?? row.RoleCode}</td>
                    <td>${row.roleName ?? row.RoleName}</td>
                    <td>${row.menuText ?? row.MenuText}</td>
                    <td>${row.menuUrl ?? row.MenuUrl}</td>
                    <td>${row.apiUrl ?? row.ApiUrl}</td>
                    <td>${(row.enabled ?? row.Enabled) ? "啟用" : "停用"}</td>
                    <td>
                        <button class="btn btn-primary" onclick='editMenuRole(${JSON.stringify(row)})'>修</button>
                        <button class="btn btn-danger" onclick="deleteMenuRole(${id})">刪</button>
                    </td>
                </tr>`;
        });
}

function editMenuRole(row) {
    document.getElementById("menuRoleId").value =
        row.id ?? row.Id;

    document.getElementById("roleCode").value =
        row.roleCode ?? row.RoleCode;

    document.getElementById("roleName").value =
        row.roleName ?? row.RoleName;

    document.getElementById("menuText").value =
        row.menuText ?? row.MenuText;

    document.getElementById("menuUrl").value =
        row.menuUrl ?? row.MenuUrl;

    document.getElementById("apiUrl").value =
        row.apiUrl ?? row.ApiUrl;

    document.getElementById("menuRoleEnabled").checked =
        row.enabled ?? row.Enabled;
}

async function saveMenuRole() {
    await postJson(
        `${IAM_API_BASE_URL}/api/roles/menu-roles/save`,
        {
            id: Number(document.getElementById("menuRoleId").value || 0),
            roleCode: document.getElementById("roleCode").value,
            roleName: document.getElementById("roleName").value,
            menuText: document.getElementById("menuText").value,
            menuUrl: document.getElementById("menuUrl").value,
            apiUrl: document.getElementById("apiUrl").value,
            enabled: document.getElementById("menuRoleEnabled").checked
        });

    await loadMenuRoles();
}

async function deleteMenuRole(id) {
    await deleteJson(
        `${IAM_API_BASE_URL}/api/roles/menu-roles/${id}`);

    await loadMenuRoles();
}

async function loadUserRoleAssigns() {
    const result =
        await getJson(
            `${IAM_API_BASE_URL}/api/roles/user-role-assigns`);

    const rows =
        result.rows ?? result.Rows;

    const body =
        document.getElementById("userRoleRows");

    body.innerHTML =
        "";

    rows.forEach(
        row => {
            const id =
                row.id ?? row.Id;

            body.innerHTML += `
                <tr>
                    <td>${id}</td>
                    <td>${row.userGuid ?? row.UserGuid}</td>
                    <td>${row.userName ?? row.UserName}</td>
                    <td>${row.roleCode ?? row.RoleCode}</td>
                    <td>${(row.enabled ?? row.Enabled) ? "啟用" : "停用"}</td>
                    <td>
                        <button class="btn btn-primary" onclick='editUserRole(${JSON.stringify(row)})'>修</button>
                        <button class="btn btn-danger" onclick="deleteUserRole(${id})">刪</button>
                    </td>
                </tr>`;
        });
}

function editUserRole(row) {
    document.getElementById("userRoleId").value =
        row.id ?? row.Id;

    document.getElementById("userGuid").value =
        row.userGuid ?? row.UserGuid;

    document.getElementById("userName").value =
        row.userName ?? row.UserName;

    document.getElementById("assignRoleCode").value =
        row.roleCode ?? row.RoleCode;

    document.getElementById("userRoleEnabled").checked =
        row.enabled ?? row.Enabled;
}

async function saveUserRoleAssign() {
    await postJson(
        `${IAM_API_BASE_URL}/api/roles/user-role-assigns/save`,
        {
            id: Number(document.getElementById("userRoleId").value || 0),
            userGuid: document.getElementById("userGuid").value,
            userName: document.getElementById("userName").value,
            roleCode: document.getElementById("assignRoleCode").value,
            enabled: document.getElementById("userRoleEnabled").checked
        });

    await loadUserRoleAssigns();
}

async function deleteUserRole(id) {
    await deleteJson(
        `${IAM_API_BASE_URL}/api/roles/user-role-assigns/${id}`);

    await loadUserRoleAssigns();
}

loadAll();
