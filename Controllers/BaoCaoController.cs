using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;
using Remedy.Api.Services;

namespace Remedy.Api.Controllers;

/// <summary>Xem báo cáo thống kê (UC18) và xuất báo cáo ra Excel (UC19).</summary>
[ApiController]
[Route("api/bao-cao")]
[Authorize(Roles = Quyen.QuanLy)]
public class BaoCaoController(BaoCaoService baoCao, XuatExcelService excel) : ControllerBase
{
    [HttpGet("tong-hop")]
    public Task<BaoCaoTongHopDto> TongHop(DateOnly tuNgay, DateOnly denNgay, int? maKTV) =>
        baoCao.TongHopAsync(tuNgay, denNgay, maKTV);

    [HttpGet("xuat-excel")]
    public async Task<IActionResult> XuatExcel(DateOnly tuNgay, DateOnly denNgay, int? maKTV)
    {
        var bc = await baoCao.TongHopAsync(tuNgay, denNgay, maKTV);
        var nguoiLap = User.Identity?.Name ?? "";
        var tep = excel.Xuat(bc, nguoiLap);
        return File(tep, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"BaoCao_Remedy_{tuNgay:yyyyMMdd}_{denNgay:yyyyMMdd}.xlsx");
    }
}
