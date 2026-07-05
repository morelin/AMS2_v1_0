// AMS2 政府標案版：本檔已加入繁體中文註解，請維持 MVC 分層與同站台 API 呼叫規範。
using IAM.Api.Models;
using IAM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace IAM.Api.Controllers;

[ApiController]
[Route("api/roles")]
public class RoleController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public RoleController(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet("menu-roles")]
    public IActionResult GetMenuRoles()
    {
        var db =
            CreateDb();

        return Ok(
            new
            {
                SourceMode = db.LastMode,
                Rows = db.ListMenuRoles()
            });
    }

    [HttpPost("menu-roles/save")]
    public IActionResult SaveMenuRole(
        [FromBody] MenuRoleRequest request)
    {
        return Ok(
            CreateDb()
                .SaveMenuRole(request));
    }

    [HttpDelete("menu-roles/{id}")]
    public IActionResult DeleteMenuRole(int id)
    {
        return Ok(
            CreateDb()
                .DeleteMenuRole(id));
    }

    [HttpGet("user-role-assigns")]
    public IActionResult GetUserRoleAssigns()
    {
        var db =
            CreateDb();

        return Ok(
            new
            {
                SourceMode = db.LastMode,
                Rows = db.ListUserRoleAssigns()
            });
    }

    [HttpPost("user-role-assigns/save")]
    public IActionResult SaveUserRoleAssign(
        [FromBody] UserRoleAssignRequest request)
    {
        return Ok(
            CreateDb()
                .SaveUserRoleAssign(request));
    }

    [HttpDelete("user-role-assigns/{id}")]
    public IActionResult DeleteUserRoleAssign(int id)
    {
        return Ok(
            CreateDb()
                .DeleteUserRoleAssign(id));
    }

    private IamDb CreateDb()
    {
        return new IamDb(
            _configuration,
            _environment);
    }
}
