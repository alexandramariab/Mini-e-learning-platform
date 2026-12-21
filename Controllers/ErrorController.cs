using Microsoft.AspNetCore.Mvc;

namespace MiniELearning.Controllers
{
    public class ErrorController : Controller
    {
        [Route("Error/{statusCode:int}")]
        public IActionResult HttpStatus(int statusCode)
        {
            if (statusCode == 403)
            {
                Response.StatusCode = 403;
                return View("AccessDenied");
            }

            Response.StatusCode = 404;
            return View("NotFound");
        }
    }
}