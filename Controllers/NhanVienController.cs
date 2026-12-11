using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Controllers;

/// <summary>
/// Quản lý nhân viên và tài khoản (UC13). Thông tin chung lưu ở NhanVien; lễ tân và quản lý có thêm dòng
/// ở bảng LeTan, kỹ thuật viên có thêm dòng ở bảng KyThuatVien. Nhân viên nghỉ việc được chuyển trạng thái, không xóa.
/// </summary>
[ApiController]
[Route("api/nhan-vien")]
[Authorize(Roles = Quyen.LeTanHoacQuanLy)]
public class NhanVienController(RemedyDbContext db) : ControllerBase
{
    /// <summary>Danh sách kỹ thuật viên đang làm việc - dùng cho ô chọn KTV khi đặt lịch.</summary>
    [HttpGet("ktv")]
    public Task<List<KyThuatVienDto>> DanhSachKyThuatVien(bool tatCa = false) =>
        db.KyThuatVien
            .Where(k => k.NhanVien.VaiTro == VaiTroNhanVien.KyThuatVien && (tatCa || k.NhanVien.DangLamViec))
            .OrderBy(k => k.MaNV)
            .Select(k => new KyThuatVienDto { MaNV = k.MaNV, HoTen = k.NhanVien.HoTen, ChuyenMon = k.ChuyenMon })
            .ToListAsync();

    [HttpGet]
    [Authorize(Roles = Quyen.QuanLy)]
    public Task<List<NhanVienDto>> DanhSach(string? q, byte? vaiTro)
    {
        var query = db.NhanVien.AsQueryable();
        var tuKhoa = (q ?? "").Trim();
        if (tuKhoa.Length > 0)
        {
            var so = TienIch.ChuanHoaSdt(tuKhoa);
            var ma = tuKhoa.StartsWith("NV", StringComparison.OrdinalIgnoreCase) && int.TryParse(tuKhoa[2..], out var m) ? m : -1;
            query = query.Where(n => n.HoTen.Contains(tuKhoa) || (so.Length >= 3 && n.SoDienThoai.Contains(so)) || n.MaNV == ma);
        }
        if (vaiTro != null) query = query.Where(n => n.VaiTro == vaiTro);

        return query.OrderBy(n => n.MaNV).Select(n => new NhanVienDto
        {
            MaNV = n.MaNV,
            HoTen = n.HoTen,
            SoDienThoai = n.SoDienThoai,
            Email = n.Email,
            VaiTro = n.VaiTro,
            ChuyenMon = n.VaiTro == VaiTroNhanVien.KyThuatVien && n.KyThuatVien != null ? n.KyThuatVien.ChuyenMon : null,
            DangLamViec = n.DangLamViec,
            TenDangNhap = n.TaiKhoan != null ? n.TaiKhoan.TenDangNhap : null
        }).ToListAsync();
    }

    [HttpPost]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<NhanVienDto>> Them(NhanVienRequest rq)
    {
        var (hoTen, sdt) = await KiemTraAsync(rq, null);
        var tenDangNhap = (rq.TenDangNhap ?? "").Trim().ToLowerInvariant();
        if (tenDangNhap.Length < 3 || tenDangNhap.Any(char.IsWhiteSpace))
            throw new NghiepVuException("Tên đăng nhập tối thiểu 3 ký tự, không chứa khoảng trắng.");
        if (await db.TaiKhoan.AnyAsync(t => t.TenDangNhap == tenDangNhap))
            throw new NghiepVuException("Tên đăng nhập đã được sử dụng.", StatusCodes.Status409Conflict);
        KiemTraMatKhau(rq.MatKhau);

        var nv = new NhanVien
        {
            HoTen = hoTen,
            SoDienThoai = sdt,
            Email = TienIch.RongThanhNull(rq.Email),
            VaiTro = rq.VaiTro,
            DangLamViec = true,
            // Lễ tân và quản lý (kiêm lễ tân) có dòng ở bảng LeTan; kỹ thuật viên có dòng ở bảng KyThuatVien
            LeTan = rq.VaiTro == VaiTroNhanVien.KyThuatVien ? null : new LeTan(),
            KyThuatVien = rq.VaiTro == VaiTroNhanVien.KyThuatVien
                ? new KyThuatVien { ChuyenMon = TienIch.RongThanhNull(rq.ChuyenMon) }
                : null,
            TaiKhoan = new TaiKhoan
            {
                TenDangNhap = tenDangNhap,
                MatKhauBam = MatKhau.Bam(rq.MatKhau!),
                DangHoatDong = true
            }
        };
        db.NhanVien.Add(nv);
        await db.SaveChangesAsync();
        return new NhanVienDto
        {
            MaNV = nv.MaNV, HoTen = nv.HoTen, SoDienThoai = nv.SoDienThoai, Email = nv.Email, VaiTro = nv.VaiTro,
            ChuyenMon = nv.KyThuatVien?.ChuyenMon, DangLamViec = true, TenDangNhap = tenDangNhap
        };
    }

    /// <summary>Sửa thông tin; nếu MatKhau có giá trị thì đặt lại mật khẩu cho nhân viên.</summary>
    [HttpPut("{maNV:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<IActionResult> Sua(int maNV, NhanVienRequest rq)
    {
        var nv = await db.NhanVien.Include(n => n.TaiKhoan).Include(n => n.LeTan).Include(n => n.KyThuatVien)
            .FirstOrDefaultAsync(n => n.MaNV == maNV);
        if (nv == null) return NotFound(new { message = "Không tìm thấy nhân viên." });
        var (hoTen, sdt) = await KiemTraAsync(rq, maNV);
        if (maNV == User.MaNV() && rq.VaiTro != VaiTroNhanVien.QuanLy)
            throw new NghiepVuException("Không thể tự bỏ vai trò quản lý của chính mình.");

        nv.HoTen = hoTen;
        nv.SoDienThoai = sdt;
        nv.Email = TienIch.RongThanhNull(rq.Email);
        nv.VaiTro = rq.VaiTro;
        await CapNhatBangConAsync(nv, rq);
        if (!string.IsNullOrEmpty(rq.MatKhau) && nv.TaiKhoan != null)
        {
            KiemTraMatKhau(rq.MatKhau);
            nv.TaiKhoan.MatKhauBam = MatKhau.Bam(rq.MatKhau);
        }
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Chuyển nghỉ việc (khóa tài khoản) hoặc kích hoạt lại.</summary>
    [HttpPost("{maNV:int}/trang-thai")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> DoiTrangThai(int maNV, DoiTrangThaiRequest rq)
    {
        var nv = await db.NhanVien.Include(n => n.TaiKhoan).FirstOrDefaultAsync(n => n.MaNV == maNV);
        if (nv == null) return NotFound(new { message = "Không tìm thấy nhân viên." });
        if (maNV == User.MaNV() && !rq.HoatDong)
            throw new NghiepVuException("Không thể tự khóa tài khoản của chính mình.");

        nv.DangLamViec = rq.HoatDong;
        if (nv.TaiKhoan != null) nv.TaiKhoan.DangHoatDong = rq.HoatDong;
        await db.SaveChangesAsync();

        var tk = nv.TaiKhoan?.TenDangNhap ?? "";
        if (rq.HoatDong)
            return new ThongBaoDto { Message = $"Đã kích hoạt lại {nv.HoTen} và mở khóa tài khoản {tk}." };

        var homNay = TienIch.HomNay();
        var lichCon = await db.LichHen.CountAsync(l => l.MaKTV == maNV && l.NgayHen >= homNay
                                                       && l.TrangThai == TrangThaiLichHen.Confirmed);
        return new ThongBaoDto
        {
            Message = $"Đã chuyển {nv.HoTen} sang nghỉ việc và khóa tài khoản {tk}." +
                      (lichCon > 0 ? $" Nhân viên còn {lichCon} lịch hẹn sắp tới, lễ tân cần đổi sang kỹ thuật viên khác." : ""),
            CanhBao = lichCon > 0
        };
    }

    /// <summary>
    /// Đồng bộ bảng con khi đổi vai trò: thêm dòng LeTan/KyThuatVien còn thiếu; dòng không còn dùng
    /// chỉ bị xóa khi chưa được tham chiếu (lịch hẹn, đăng ký gói, ca làm việc), để giữ lịch sử.
    /// </summary>
    private async Task CapNhatBangConAsync(NhanVien nv, NhanVienRequest rq)
    {
        var laKtv = rq.VaiTro == VaiTroNhanVien.KyThuatVien;
        if (laKtv)
        {
            if (nv.KyThuatVien == null) nv.KyThuatVien = new KyThuatVien { MaNV = nv.MaNV };
            nv.KyThuatVien.ChuyenMon = TienIch.RongThanhNull(rq.ChuyenMon);
            if (nv.LeTan != null && !await db.DangKyGoi.AnyAsync(d => d.MaLeTan == nv.MaNV)
                                 && !await db.LichHen.AnyAsync(l => l.MaLeTan == nv.MaNV))
                db.LeTan.Remove(nv.LeTan);
        }
        else
        {
            if (nv.LeTan == null) nv.LeTan = new LeTan { MaNV = nv.MaNV };
            if (nv.KyThuatVien != null && !await db.LichHen.AnyAsync(l => l.MaKTV == nv.MaNV)
                                       && !await db.CaLamViec.AnyAsync(c => c.MaKTV == nv.MaNV))
                db.KyThuatVien.Remove(nv.KyThuatVien);
        }
    }

    private async Task<(string HoTen, string Sdt)> KiemTraAsync(NhanVienRequest rq, int? maNV)
    {
        var hoTen = TienIch.RongThanhNull(rq.HoTen);
        var sdt = TienIch.ChuanHoaSdt(rq.SoDienThoai);
        if (hoTen == null || sdt.Length == 0)
            throw new NghiepVuException("Vui lòng nhập đủ họ tên và số điện thoại.");
        if (sdt.Length < 9 || sdt.Length > 11 || sdt[0] != '0')
            throw new NghiepVuException("Số điện thoại không hợp lệ (9-11 chữ số, bắt đầu bằng 0).");
        if (rq.VaiTro is < VaiTroNhanVien.LeTan or > VaiTroNhanVien.QuanLy)
            throw new NghiepVuException("Vui lòng chọn vai trò.");
        if (rq.VaiTro == VaiTroNhanVien.KyThuatVien && TienIch.RongThanhNull(rq.ChuyenMon) == null)
            throw new NghiepVuException("Vui lòng chọn chuyên môn cho kỹ thuật viên.");
        var boQua = maNV ?? 0;
        if (await db.NhanVien.AnyAsync(n => n.SoDienThoai == sdt && n.MaNV != boQua))
            throw new NghiepVuException("Số điện thoại đã thuộc về một nhân viên khác.", StatusCodes.Status409Conflict);
        return (hoTen, sdt);
    }

    private static void KiemTraMatKhau(string? matKhau)
    {
        if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 8)
            throw new NghiepVuException("Mật khẩu tối thiểu 8 ký tự.");
    }
}
