using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webGLCv2.Services;

namespace webGLCv2.Controllers;


[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/[controller]")]
[ApiController]

public sealed class LenhXuatKhoController : ControllerBase
{
    private const string ValidToken = "everlink-company";
    private readonly LegacyCustomerPortalService _legacyCustomerPortalService;

    public LenhXuatKhoController(LegacyCustomerPortalService legacyCustomerPortalService)
    {
        _legacyCustomerPortalService = legacyCustomerPortalService;
    }

    public sealed class KiemTraLenhXuatRequest
    {
        public string SoLenhXuat { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
    }

    /// <summary>
    /// Forward request kiểm tra lệnh xuất kho từ web public vào API nội bộ
    /// POST: api/LenhXuatKho/KiemTra
    /// </summary>
    [HttpPost("KiemTra")]
    public async Task<IActionResult> KiemTra([FromBody] KiemTraLenhXuatRequest request, CancellationToken cancellationToken)
    {
        // Kiểm tra token trước khi xử lý tiếp
        if (!string.Equals(request.Token?.Trim(), ValidToken, StringComparison.Ordinal))
        {
            return Unauthorized(new { Success = false, Message = "Token không hợp lệ hoặc không có quyền truy cập." });
        }

        if (request == null || string.IsNullOrWhiteSpace(request.SoLenhXuat))
        {
            return BadRequest("Vui lòng nhập số lệnh xuất.");
        }

        try
        {
            var jsonResult = await _legacyCustomerPortalService.KiemTraVaLayThongTinLenhXuatKhoAsync(
                request.SoLenhXuat,
                cancellationToken
            );

            // Trả về nguyên vẹn JSON từ API nội bộ với Content-Type application/json
            return Content(jsonResult, "application/json");
        }
        catch (FileNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, Message = ex.Message });
        }
    }
}