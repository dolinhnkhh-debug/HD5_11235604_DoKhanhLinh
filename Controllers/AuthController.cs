using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Controllers;

/// <summary>Đăng nhập (UC01), đăng xuất và lấy thông tin người dùng hiện tại.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(RemedyDbContext db) : ControllerBase
{
    private const int SoLanSaiToiDa = 5;
    private static readonly TimeSpan ThoiGianKhoa = TimeSpan.FromMinutes(15);

    // Đếm số lần nhập sai liên tiếp theo tên đăng nhập (lưu trong bộ nhớ máy chủ).
    private static readonly ConcurrentDictionary<string, (int SoLanSai, DateTime? KhoaDen)> LanSai = new();

    [HttpPost("dang-nhap")]
    [AllowAnonymous]
    public async Task<ActionResult<NguoiDungDto>> DangNhap(DangNhapRequest rq)
    {
        var ten = (rq.TenDangNhap ?? "").Trim().ToLowerInvariant();
        if (ten.Length == 0 || string.IsNullOrEmpty(rq.MatKhau))
            throw new NghiepVuException("Vui lòng nhập tên đăng nhập và mật khẩu.");

        if (LanSai.TryGetValue(ten, out var tt) && tt.KhoaDen > DateTime.Now)
            throw new NghiepVuException(
                $"Tài khoản tạm khóa do nhập sai {SoLanSaiToiDa} lần liên tiếp. Thử lại sau {tt.KhoaDen:HH:mm} hoặc liên hệ quản lý.",
                StatusCodes.Status401Unauthorized);

        var tk = await db.TaiKhoan.Include(t => t.NhanVien).ThenInclude(n => n.KyThuatVien).FirstOrDefaultAsync(t => t.TenDangNhap == ten);
        if (tk == null || !MatKhau.KiemTra(rq.MatKhau, tk.MatKhauBam))
        {
            var soLan = (LanSai.TryGetValue(ten, out var cu) && cu.KhoaDen == null ? cu.SoLanSai : 0) + 1;
            if (soLan >= SoLanSaiToiDa)
            {
                LanSai[ten] = (0, DateTime.Now.Add(ThoiGianKhoa));
                throw new NghiepVuException(
                    $"Tên đăng nhập hoặc mật khẩu không đúng. Tài khoản tạm khóa {ThoiGianKhoa.TotalMinutes:0} phút.",
                    StatusCodes.Status401Unauthorized);
            }
            LanSai[ten] = (soLan, null);
            throw new NghiepVuException(
                $"Tên đăng nhập hoặc mật khẩu không đúng. Còn {SoLanSaiToiDa - soLan} lần thử.",
                StatusCodes.Status401Unauthorized);
        }
        if (!tk.DangHoatDong || !tk.NhanVien.DangLamViec)
            throw new NghiepVuException("Tài khoản đã bị khóa. Vui lòng liên hệ quản lý.", StatusCodes.Status401Unauthorized);

        LanSai.TryRemove(ten, out _);
        tk.LanDangNhapCuoi = DateTime.Now;
        await db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, tk.MaNV.ToString()),
            new(ClaimTypes.Name, tk.NhanVien.HoTen),
            new(ClaimTypes.Role, VaiTroNhanVien.TenQuyen(tk.NhanVien.VaiTro)),
            new("TenDangNhap", tk.TenDangNhap)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = rq.GhiNho });

        return TaoDto(tk.NhanVien, tk.TenDangNhap);
    }

    [HttpPost("dang-xuat")]
    [AllowAnonymous]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [HttpGet("toi")]
    [Authorize]
    public async Task<ActionResult<NguoiDungDto>> Toi()
    {
        var tk = await db.TaiKhoan.Include(t => t.NhanVien).ThenInclude(n => n.KyThuatVien).FirstOrDefaultAsync(t => t.MaNV == User.MaNV());
        if (tk == null || !tk.DangHoatDong || !tk.NhanVien.DangLamViec)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Unauthorized(new { message = "Phiên đăng nhập không còn hiệu lực." });
        }
        return TaoDto(tk.NhanVien, tk.TenDangNhap);
    }

    private static NguoiDungDto TaoDto(NhanVien nv, string tenDangNhap) => new()
    {
        MaNV = nv.MaNV,
        HoTen = nv.HoTen,
        VaiTro = nv.VaiTro,
        TenVaiTro = VaiTroNhanVien.TenHienThi(nv.VaiTro),
        TenDangNhap = tenDangNhap,
        ChuyenMon = nv.KyThuatVien?.ChuyenMon
    };
}
