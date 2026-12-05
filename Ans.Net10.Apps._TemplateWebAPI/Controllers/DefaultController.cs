using Microsoft.AspNetCore.Mvc;

namespace Ans.Net10.Apps._TemplateWebAPI.Controllers
{

    [Route("/")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class DefaultController
        : Controller
    {

        [HttpGet("")]
        public IActionResult Index()
        {
            return View();
        }

    }

}
