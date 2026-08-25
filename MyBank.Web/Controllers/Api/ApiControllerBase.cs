using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyBank.Web.Contracts;
using MyBank.Web.Services;

namespace MyBank.Web.Controllers.Api;

[ApiController]
[Authorize]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid UserId => User.GetUserId();

    protected IActionResult Handle<T>(ServiceResult<T> result) =>
        result.Succeeded
            ? Ok(new { success = true, result.Message, result.Data })
            : BadRequest(new { success = false, result.Message });
}
