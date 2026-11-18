
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace sitetrack_02.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TestController : ControllerBase
    {
        [HttpGet("secure")]
        public IActionResult Secure()
        {
            return Ok(new
            {
                message = "JWT Authentication is working!",
                user = User.Identity?.Name,
                isAuthenticated = User.Identity?.IsAuthenticated
            });
        }
    }
}
