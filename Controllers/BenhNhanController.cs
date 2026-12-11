using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;
using Remedy.Api.Services;

namespace Remedy.Api.Controllers;

/// <summary>Quản lý bệnh nhân (UC08): tra cứu, xem và sửa hồ sơ. Hồ sơ mới được tạo cùng lúc mua gói (UC02).</summary>
[ApiController]
[Route("api/benh-nhan")]
[Authorize(Roles = Quyen.LeTanHoacQuanLy)]
public class BenhNhanController(RemedyDbContext db) : ControllerBase
{
    private static readonly string[] GioiTinhHopLe = ["Nam", "Nữ", "Khác"];

    /// <summary>
    /// Tìm bệnh nhân theo họ tên, số điện thoại hoặc mã (BN0042 / 42).
    /// tinhTrangGoi: "dang-co" - đang có gói sử dụng; "khong" - chưa có hoặc đã hết gói.
    /// </summary>
    [HttpGet]
    public async Task<List<BenhNhanTomTatDto>> DanhSach(string? q, string? tinhTrangGoi, int soLuong = 100)
    {
        var query = db.BenhNhan.AsQueryable();
        var tuKhoa = (q ?? "").Trim();
        if (tuKhoa.Length > 0)
        {
            var so = TienIch.ChuanHoaSdt(tuKhoa);
            var maSo = tuKhoa.StartsWith("BN", StringComparison.OrdinalIgnoreCase) && int.TryParse(tuKhoa[2..], out var m) ? m
                : int.TryParse(tuKhoa, out var m2) && tuKhoa.Length <= 5 ? m2 : -1;
            query = query.Where(b => b.HoTen.Contains(tuKhoa)
                                     || (so.Length >= 3 && b.SoDienThoai.Contains(so))
                                     || b.MaBN == maSo);
        }
        if (tinhTrangGoi == "dang-co")
            query = query.Where(b => b.DangKyGoi.Any(d => d.TrangThai == TrangThaiGoi.DangSuDung));
        else if (tinhTrangGoi == "khong")
            query = query.Where(b => !b.DangKyGoi.Any(d => d.TrangThai == TrangThaiGoi.DangSuDung));

        var ds = await query
            .OrderByDescending(b => b.MaBN)
            .Take(Math.Clamp(soLuong, 1, 500))
            .Select(b => new BenhNhanTomTatDto
            {
                MaBN = b.MaBN,
                HoTen = b.HoTen,
                SoDienThoai = b.SoDienThoai,
                GioiTinh = b.GioiTinh,
                NgaySinh = b.NgaySinh
            })
            .ToListAsync();
        if (ds.Count == 0) return ds;

        // Gói đang dùng và lịch hẹn sắp tới của các bệnh nhân trong danh sách
        var maBNs = ds.Select(b => b.MaBN).ToList();
        var goi = await db.DangKyGoi
            .Where(d => maBNs.Contains(d.MaBN) && d.TrangThai == TrangThaiGoi.DangSuDung)
            .ChieuDto()
            .ToListAsync();
        var homNay = TienIch.HomNay();
        var lich = await db.LichHen
            .Where(l => maBNs.Contains(l.DangKyGoi.MaBN) && l.NgayHen >= homNay && l.TrangThai == TrangThaiLichHen.Confirmed)
            .Select(l => new { l.DangKyGoi.MaBN, l.NgayHen, l.GioBatDau })
            .ToListAsync();

        foreach (var b in ds)
        {
            var g = goi.Where(x => x.MaBN == b.MaBN).OrderByDescending(x => x.NgayDangKy).FirstOrDefault();
            if (g != null)
            {
                b.GoiDangDung = g.TenGoi;
                b.SoBuoiConLai = g.SoBuoiConLai;
                b.TongSoBuoi = g.TongSoBuoi;
            }
            var l = lich.Where(x => x.MaBN == b.MaBN).OrderBy(x => x.NgayHen).ThenBy(x => x.GioBatDau).FirstOrDefault();
            if (l != null)
            {
                b.NgayHenToi = l.NgayHen;
                b.GioHenToi = l.GioBatDau;
            }
        }
        return ds;
    }

    [HttpGet("{maBN:int}")]
    public async Task<ActionResult<BenhNhanChiTietDto>> ChiTiet(int maBN)
    {
        var bn = await db.BenhNhan.FirstOrDefaultAsync(b => b.MaBN == maBN);
        if (bn == null) return NotFound(new { message = "Không tìm thấy bệnh nhân." });

        var homNay = TienIch.HomNay();
        var dto = new BenhNhanChiTietDto
        {
            MaBN = bn.MaBN,
            HoTen = bn.HoTen,
            SoDienThoai = bn.SoDienThoai,
            NgaySinh = bn.NgaySinh,
            GioiTinh = bn.GioiTinh,
            DiaChi = bn.DiaChi,
            GhiChu = bn.GhiChu,
            NgayDangKyDau = await db.DangKyGoi.Where(d => d.MaBN == maBN)
                .OrderBy(d => d.NgayDangKy).Select(d => (DateOnly?)d.NgayDangKy).FirstOrDefaultAsync(),
            Goi = await db.DangKyGoi.Where(d => d.MaBN == maBN)
                .OrderBy(d => d.TrangThai).ThenByDescending(d => d.NgayDangKy)
                .ChieuDto().ToListAsync(),
            BuoiGanDay = await db.LichHen
                .Where(l => l.DangKyGoi.MaBN == maBN && (l.NgayHen < homNay || l.TrangThai >= TrangThaiLichHen.CheckedIn))
                .OrderByDescending(l => l.NgayHen).ThenByDescending(l => l.GioBatDau)
                .Take(8).ChieuDto().ToListAsync(),
            LichSapToi = await db.LichHen
                .Where(l => l.DangKyGoi.MaBN == maBN && l.NgayHen >= homNay && l.TrangThai == TrangThaiLichHen.Confirmed)
                .OrderBy(l => l.NgayHen).ThenBy(l => l.GioBatDau)
                .Take(10).ChieuDto().ToListAsync()
        };
        return dto;
    }

    [HttpPut("{maBN:int}")]
    public async Task<IActionResult> Sua(int maBN, BenhNhanRequest rq)
    {
        var bn = await db.BenhNhan.FirstOrDefaultAsync(b => b.MaBN == maBN);
        if (bn == null) return NotFound(new { message = "Không tìm thấy bệnh nhân." });
        var (hoTen, sdt) = KiemTra(rq);
        var trung = await db.BenhNhan.FirstOrDefaultAsync(b => b.SoDienThoai == sdt && b.MaBN != maBN);
        if (trung != null)
            throw new NghiepVuException($"Số điện thoại đã thuộc về bệnh nhân BN{trung.MaBN:0000} - {trung.HoTen}.",
                StatusCodes.Status409Conflict);

        bn.HoTen = hoTen;
        bn.SoDienThoai = sdt;
        bn.NgaySinh = rq.NgaySinh;
        bn.GioiTinh = TienIch.RongThanhNull(rq.GioiTinh);
        bn.DiaChi = TienIch.RongThanhNull(rq.DiaChi);
        bn.GhiChu = TienIch.RongThanhNull(rq.GhiChu);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Kiểm tra dữ liệu hồ sơ bệnh nhân; dùng chung khi đăng ký bệnh nhân mới (UC02) và khi sửa hồ sơ.</summary>
    internal static (string HoTen, string Sdt) KiemTra(BenhNhanRequest rq)
    {
        var hoTen = TienIch.RongThanhNull(rq.HoTen);
        var sdt = TienIch.ChuanHoaSdt(rq.SoDienThoai);
        if (hoTen == null || sdt.Length == 0)
            throw new NghiepVuException("Vui lòng nhập đủ họ tên và số điện thoại.");
        if (sdt.Length < 9 || sdt.Length > 11 || sdt[0] != '0')
            throw new NghiepVuException("Số điện thoại không hợp lệ (9-11 chữ số, bắt đầu bằng 0).");
        if (rq.GioiTinh != null && rq.GioiTinh.Length > 0 && !GioiTinhHopLe.Contains(rq.GioiTinh))
            throw new NghiepVuException("Giới tính không hợp lệ.");
        if (rq.NgaySinh != null && rq.NgaySinh > TienIch.HomNay())
            throw new NghiepVuException("Ngày sinh không được sau ngày hôm nay.");
        if (hoTen.Length > 100) throw new NghiepVuException("Họ tên tối đa 100 ký tự.");
        return (hoTen, sdt);
    }
}
