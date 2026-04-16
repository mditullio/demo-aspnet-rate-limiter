using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DemoAspNetRateLimiter.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class HelloController : ControllerBase
    {

        [HttpGet]
        public string Get()
        {
            return $"Hello, {User.Identity?.Name ?? "Anonymous"}!";
        }

    }
}
