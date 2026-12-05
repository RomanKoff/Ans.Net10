using Ans.Net10.Common;
using Microsoft.AspNetCore.Mvc;

namespace Ans.Net10.Apps._TemplateWebAPI.Controllers
{

    [ApiController]
    [Route("v1")]
    public class V1ApiController
        : ControllerBase
    {

        [Tags("Пример")]
        [HttpGet("get-sample")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
        public async Task<IActionResult> GetSample(
            CancellationToken cancellationToken = default)
        {
            var model1 = SuppLangRu.GetSample();
            return Ok(model1);
        }


        [Tags("Пример")]
        [HttpGet("get-sample2")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
        public async Task<IActionResult> GetSample2(
            CancellationToken cancellationToken = default)
        {
            var model1 = SuppLangRu.GetSample();
            return Ok(model1);
        }

    }

}
