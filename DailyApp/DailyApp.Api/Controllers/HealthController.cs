using DailyApp.Api.ApiResponses;
using Microsoft.AspNetCore.Mvc;

namespace DailyApp.Api.Controllers
{
    /// <summary>
    /// 健康检查接口
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        /// <summary>
        /// 服务健康检查
        /// </summary>
        /// <returns>服务健康状态信息</returns>
        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new ApiResponse
            {
                ResultCode = 1,
                Msg = "ok",
                ResultData = new
                {
                    status = "healthy",
                    service = "DailyApp.Api",
                    timestamp = DateTime.UtcNow
                }
            });
        }
    }
}
