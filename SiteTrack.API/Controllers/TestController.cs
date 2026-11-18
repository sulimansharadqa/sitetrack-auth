using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace sitetrack_02.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        // Admin only
        [Authorize(Roles = "Admin")]
        [HttpGet("admin")]
        public IActionResult Admin()
        {
            return Ok("Welcome Admin!");
        }

        // Project Manager only
        [Authorize(Roles = "Project Manager")]
        [HttpGet("manager")]
        public IActionResult Manager()
        {
            return Ok("Welcome Project Manager!");
        }

        // Site Engineer only
        [Authorize(Roles = "Site Engineer")]
        [HttpGet("engineer")]
        public IActionResult Engineer()
        {
            return Ok("Welcome Site Engineer!");
        }
    }
}