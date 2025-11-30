using Microsoft.AspNetCore.Mvc;

namespace Umbraco16Demo.Controllers
{
    // temporary test controller
    public class TestController : Controller
    {
        [HttpGet("/test/hello")]
        public IActionResult Hello() => Content("Hello from MVC");
    }
}
