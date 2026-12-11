using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Controllers;

/// <summary>Quản lý danh mục gói liệu trình (UC12). Gói không bị xóa, chỉ ngừng áp dụng.</summary>
[ApiController]
[Route("api/goi-lieu-trinh")]
[Authorize(Roles = Quyen.LeTanHoacQuanLy)]
public class GoiLieuTrinhController(RemedyDbContext db) : ControllerBase
{
    /// <param name="trangThai">"ap-dung" | "ngung" | bỏ trống = tất cả</param>
    [HttpGet]
    public Task<List<GoiLieuTrinhDto>> DanhSach(string? q, string? trangThai, int? maLoai)
    {
        var query = db.GoiLieuTrinh.AsQueryable();
        var tuKhoa = (q ?? "").Trim();
        if (tuKhoa.Length > 0)
        {
            var ma = tuKhoa.StartsWith("G", StringComparison.OrdinalIgnoreCase) && int.TryParse(tuKhoa[1..], out var m) ? m : -1;
            query = query.Where(g => g.TenGoi.Contains(tuKhoa) || g.MaGoi == ma);
        }
        if (maLoai != null) query = query.Where(g => g.MaLoai == maLoai);
        if (trangThai == "ap-dung") query = query.Where(g => g.DangHoatDong);
        else if (trangThai == "ngung") query = query.Where(g => !g.DangHoatDong);

        return query.OrderBy(g => g.MaGoi).Select(g => new GoiLieuTrinhDto
        {
            MaGoi = g.MaGoi,
            MaLoai = g.MaLoai,
            TenLoai = g.LoaiTriLieu.TenLoai,
            TenGoi = g.TenGoi,
            SoBuoi = g.SoBuoi,
            ThoiLuongBuoi = g.ThoiLuongBuoi,
            Gia = g.Gia,
            MoTa = g.MoTa,
            DangHoatDong = g.DangHoatDong,
            LuotDangKy = g.DangKyGoi.Count()
        }).ToListAsync();
    }

    [HttpPost]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<GoiLieuTrinhDto>> Them(GoiLieuTrinhRequest rq)
    {
        var ten = await KiemTraAsync(rq, null);
        var goi = new GoiLieuTrinh
        {
            MaLoai = rq.MaLoai,
            TenGoi = ten,
            SoBuoi = rq.SoBuoi,
            ThoiLuongBuoi = rq.ThoiLuongBuoi,
            Gia = rq.Gia,
            MoTa = TienIch.RongThanhNull(rq.MoTa),
            DangHoatDong = true
        };
        db.GoiLieuTrinh.Add(goi);
        await db.SaveChangesAsync();
        var tenLoai = await db.LoaiTriLieu.Where(l => l.MaLoai == goi.MaLoai).Select(l => l.TenLoai).FirstAsync();
        return new GoiLieuTrinhDto
        {
            MaGoi = goi.MaGoi, MaLoai = goi.MaLoai, TenLoai = tenLoai, TenGoi = goi.TenGoi, SoBuoi = goi.SoBuoi, ThoiLuongBuoi = goi.ThoiLuongBuoi,
            Gia = goi.Gia, MoTa = goi.MoTa, DangHoatDong = true, LuotDangKy = 0
        };
    }

    /// <summary>Sửa gói: số buổi và giá mới chỉ áp dụng cho lượt đăng ký mới; lượt đã đăng ký giữ số buổi còn lại và giá lúc mua.</summary>
    [HttpPut("{maGoi:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<IActionResult> Sua(int maGoi, GoiLieuTrinhRequest rq)
    {
        var goi = await db.GoiLieuTrinh.FirstOrDefaultAsync(g => g.MaGoi == maGoi);
        if (goi == null) return NotFound(new { message = "Không tìm thấy gói." });
        goi.TenGoi = await KiemTraAsync(rq, maGoi);
        goi.MaLoai = rq.MaLoai;
        goi.SoBuoi = rq.SoBuoi;
        goi.ThoiLuongBuoi = rq.ThoiLuongBuoi;
        goi.Gia = rq.Gia;
        goi.MoTa = TienIch.RongThanhNull(rq.MoTa);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{maGoi:int}/trang-thai")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> DoiTrangThai(int maGoi, DoiTrangThaiRequest rq)
    {
        var goi = await db.GoiLieuTrinh.FirstOrDefaultAsync(g => g.MaGoi == maGoi);
        if (goi == null) return NotFound(new { message = "Không tìm thấy gói." });
        goi.DangHoatDong = rq.HoatDong;
        await db.SaveChangesAsync();
        var ma = $"G{goi.MaGoi:00}";
        return new ThongBaoDto
        {
            Message = rq.HoatDong
                ? $"Đã áp dụng lại gói {ma} - {goi.TenGoi}."
                : $"Đã ngừng áp dụng gói {ma} - {goi.TenGoi}. Các lượt đã đăng ký vẫn đặt lịch được đến khi hết buổi."
        };
    }

    private async Task<string> KiemTraAsync(GoiLieuTrinhRequest rq, int? maGoi)
    {
        var ten = TienIch.RongThanhNull(rq.TenGoi) ?? throw new NghiepVuException("Vui lòng nhập tên gói.");
        if (!await db.LoaiTriLieu.AnyAsync(l => l.MaLoai == rq.MaLoai))
            throw new NghiepVuException("Vui lòng chọn loại trị liệu của gói.");
        if (ten.Length > 150) throw new NghiepVuException("Tên gói tối đa 150 ký tự.");
        if (rq.SoBuoi <= 0 || rq.SoBuoi > 100) throw new NghiepVuException("Số buổi phải từ 1 đến 100.");
        if (rq.ThoiLuongBuoi < 15 || rq.ThoiLuongBuoi > 240) throw new NghiepVuException("Thời lượng một buổi phải từ 15 đến 240 phút.");
        if (rq.Gia < 0) throw new NghiepVuException("Giá gói không được âm.");
        var boQua = maGoi ?? 0;
        if (await db.GoiLieuTrinh.AnyAsync(g => g.TenGoi == ten && g.MaGoi != boQua))
            throw new NghiepVuException("Tên gói đã tồn tại.", StatusCodes.Status409Conflict);
        return ten;
    }
}
