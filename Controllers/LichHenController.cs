using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;
using Remedy.Api.Services;

namespace Remedy.Api.Controllers;

/// <summary>
/// Lịch hẹn: đặt lịch (UC03), đổi lịch (UC04), check-in (UC05), không đến (UC06),
/// xem danh sách (UC07), lịch làm việc cá nhân của KTV (UC09) và hoàn thành buổi (UC10).
/// </summary>
[ApiController]
[Route("api/lich-hen")]
[Authorize]
public class LichHenController(RemedyDbContext db, DatLichService datLich, BuoiTriLieuService buoi) : ControllerBase
{
    // ------------------------------------------------------------------ UC07 - xem lịch (lễ tân, quản lý)
    [HttpGet]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public Task<List<LichHenDto>> TheoNgay(DateOnly? ngay, int? maKTV)
    {
        var d = ngay ?? TienIch.HomNay();
        return db.LichHen
            .Where(l => l.NgayHen == d && (maKTV == null || l.MaKTV == maKTV))
            .OrderBy(l => l.GioBatDau).ThenBy(l => l.MaKTV)
            .ChieuDto()
            .ToListAsync();
    }

    /// <summary>Tìm các lịch hẹn chưa diễn ra của bệnh nhân (theo tên hoặc số điện thoại) - dùng ở màn Đổi lịch.</summary>
    [HttpGet("tim")]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public Task<List<LichHenDto>> Tim(string? q)
    {
        var tuKhoa = (q ?? "").Trim();
        var so = TienIch.ChuanHoaSdt(tuKhoa);
        var tuNgay = TienIch.HomNay().AddDays(-1);
        return db.LichHen
            .Where(l => l.TrangThai == TrangThaiLichHen.Confirmed && l.NgayHen >= tuNgay
                        && (tuKhoa.Length == 0
                            || l.DangKyGoi.BenhNhan.HoTen.Contains(tuKhoa)
                            || (so.Length >= 3 && l.DangKyGoi.BenhNhan.SoDienThoai.Contains(so))))
            .OrderBy(l => l.NgayHen).ThenBy(l => l.GioBatDau)
            .Take(30)
            .ChieuDto()
            .ToListAsync();
    }

    [HttpGet("{maLH:int}")]
    public async Task<ActionResult<LichHenDto>> ChiTiet(int maLH)
    {
        var lh = await db.LichHen.Where(l => l.MaLH == maLH).ChieuDto().FirstOrDefaultAsync();
        if (lh == null) return NotFound(new { message = "Không tìm thấy lịch hẹn." });
        if (User.IsInRole(Quyen.KyThuatVien) && lh.MaKTV != User.MaNV()) return Forbid();
        return lh;
    }

    // ------------------------------------------------------------------ UC03, UC04 - tìm khung trống
    /// <summary>
    /// Khung trống trong 7 ngày kể từ tuNgay cho một gói: kỹ thuật viên đang trong ca, rảnh,
    /// và một giường đúng loại trị liệu cùng rảnh. boQua = mã lịch đang đổi (UC04).
    /// </summary>
    [HttpGet("khung-trong")]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public Task<List<KhungTrongDto>> KhungTrong(int maDKG, DateOnly? tuNgay, int? maKTV, int? boQua) =>
        datLich.TimKhungTrongAsync(maDKG, tuNgay ?? TienIch.HomNay(), maKTV, boQua);

    // ------------------------------------------------------------------ UC03 - đặt lịch
    [HttpPost]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public async Task<ActionResult<LichHenDto>> DatLich(DatLichRequest rq)
    {
        var maLH = await datLich.DatLichAsync(rq, User.MaNV());
        var dto = await db.LichHen.Where(l => l.MaLH == maLH).ChieuDto().FirstAsync();
        return CreatedAtAction(nameof(ChiTiet), new { maLH }, dto);
    }

    // ------------------------------------------------------------------ UC04 - đổi lịch
    [HttpPut("{maLH:int}/doi-lich")]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public async Task<ActionResult<LichHenDto>> DoiLich(int maLH, DoiLichRequest rq)
    {
        await datLich.DoiLichAsync(maLH, rq, User.Identity?.Name ?? "");
        return await db.LichHen.Where(l => l.MaLH == maLH).ChieuDto().FirstAsync();
    }

    // ------------------------------------------------------------------ UC05, UC06 - tiếp đón
    [HttpPost("{maLH:int}/check-in")]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public async Task<ActionResult<LichHenDto>> CheckIn(int maLH)
    {
        await buoi.CheckInAsync(maLH);
        return await db.LichHen.Where(l => l.MaLH == maLH).ChieuDto().FirstAsync();
    }

    [HttpPost("{maLH:int}/khong-den")]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public async Task<ActionResult<LichHenDto>> KhongDen(int maLH)
    {
        await buoi.GhiNhanKhongDenAsync(maLH);
        return await db.LichHen.Where(l => l.MaLH == maLH).ChieuDto().FirstAsync();
    }

    // ------------------------------------------------------------------ UC09, UC10 - kỹ thuật viên
    [HttpGet("cua-toi")]
    [Authorize(Roles = Quyen.KyThuatVien)]
    public Task<List<LichHenDto>> CuaToi(DateOnly? ngay)
    {
        var d = ngay ?? TienIch.HomNay();
        var maKTV = User.MaNV();
        return db.LichHen
            .Where(l => l.MaKTV == maKTV && l.NgayHen == d)
            .OrderBy(l => l.GioBatDau)
            .ChieuDto()
            .ToListAsync();
    }

    [HttpPost("{maLH:int}/hoan-thanh")]
    [Authorize(Roles = Quyen.KyThuatVien)]
    public async Task<ActionResult<LichHenDto>> HoanThanh(int maLH, HoanThanhRequest rq)
    {
        await buoi.HoanThanhBuoiAsync(maLH, rq.MucDoDau, rq.KetQuaBuoi, User.MaNV());
        return await db.LichHen.Where(l => l.MaLH == maLH).ChieuDto().FirstAsync();
    }

    /// <summary>Mức độ đau và kết quả của buổi hoàn thành gần nhất trước buổi này trong cùng gói.</summary>
    [HttpGet("{maLH:int}/buoi-truoc")]
    public async Task<ActionResult<BuoiTruocDto?>> BuoiTruoc(int maLH)
    {
        var lh = await db.LichHen.FirstOrDefaultAsync(l => l.MaLH == maLH);
        if (lh == null) return NotFound(new { message = "Không tìm thấy lịch hẹn." });
        if (User.IsInRole(Quyen.KyThuatVien) && lh.MaKTV != User.MaNV()) return Forbid();

        var truoc = await db.LichHen
            .Where(l => l.MaDKG == lh.MaDKG && l.TrangThai == TrangThaiLichHen.Completed
                        && (l.NgayHen < lh.NgayHen || (l.NgayHen == lh.NgayHen && l.GioBatDau < lh.GioBatDau)))
            .OrderByDescending(l => l.NgayHen).ThenByDescending(l => l.GioBatDau)
            .ChieuDto()
            .FirstOrDefaultAsync();
        if (truoc == null) return Ok(null);
        return new BuoiTruocDto
        {
            NgayHen = truoc.NgayHen,
            BuoiSo = truoc.BuoiSo,
            TenKTV = truoc.TenKTV,
            MucDoDau = truoc.MucDoDau,
            KetQuaBuoi = truoc.KetQuaBuoi
        };
    }
}
