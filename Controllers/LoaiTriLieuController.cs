using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Controllers;

/// <summary>Danh mục loại trị liệu (thuộc UC12): nối gói liệu trình với phòng có thiết bị phù hợp.</summary>
[ApiController]
[Route("api/loai-tri-lieu")]
[Authorize(Roles = Quyen.LeTanHoacQuanLy)]
public class LoaiTriLieuController(RemedyDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<LoaiTriLieuDto>> DanhSach() =>
        db.LoaiTriLieu.OrderBy(l => l.MaLoai).Select(l => new LoaiTriLieuDto
        {
            MaLoai = l.MaLoai,
            TenLoai = l.TenLoai,
            SoGoi = l.GoiLieuTrinh.Count(),
            SoPhong = l.Phong.Count()
        }).ToListAsync();

    [HttpPost]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<LoaiTriLieuDto>> Them(LoaiTriLieuRequest rq)
    {
        var ten = await KiemTraAsync(rq, null);
        var l = new LoaiTriLieu { TenLoai = ten };
        db.LoaiTriLieu.Add(l);
        await db.SaveChangesAsync();
        return new LoaiTriLieuDto { MaLoai = l.MaLoai, TenLoai = l.TenLoai };
    }

    [HttpPut("{maLoai:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<IActionResult> Sua(int maLoai, LoaiTriLieuRequest rq)
    {
        var l = await db.LoaiTriLieu.FirstOrDefaultAsync(x => x.MaLoai == maLoai);
        if (l == null) return NotFound(new { message = "Không tìm thấy loại trị liệu." });
        l.TenLoai = await KiemTraAsync(rq, maLoai);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Chỉ xóa được loại chưa gắn với gói hay phòng nào.</summary>
    [HttpDelete("{maLoai:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> Xoa(int maLoai)
    {
        var l = await db.LoaiTriLieu.FirstOrDefaultAsync(x => x.MaLoai == maLoai);
        if (l == null) return NotFound(new { message = "Không tìm thấy loại trị liệu." });
        if (await db.GoiLieuTrinh.AnyAsync(g => g.MaLoai == maLoai) || await db.Phong.AnyAsync(p => p.MaLoai == maLoai))
            throw new NghiepVuException("Loại trị liệu đang được dùng cho gói hoặc phòng nên không xóa được.", StatusCodes.Status409Conflict);
        db.LoaiTriLieu.Remove(l);
        await db.SaveChangesAsync();
        return new ThongBaoDto { Message = $"Đã xóa loại trị liệu {l.TenLoai}." };
    }

    private async Task<string> KiemTraAsync(LoaiTriLieuRequest rq, int? maLoai)
    {
        var ten = TienIch.RongThanhNull(rq.TenLoai) ?? throw new NghiepVuException("Vui lòng nhập tên loại trị liệu.");
        if (ten.Length > 100) throw new NghiepVuException("Tên loại trị liệu tối đa 100 ký tự.");
        var boQua = maLoai ?? 0;
        if (await db.LoaiTriLieu.AnyAsync(l => l.TenLoai == ten && l.MaLoai != boQua))
            throw new NghiepVuException("Tên loại trị liệu đã tồn tại.", StatusCodes.Status409Conflict);
        return ten;
    }
}
