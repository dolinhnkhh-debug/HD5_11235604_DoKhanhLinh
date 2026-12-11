using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Controllers;

/// <summary>
/// Quản lý phòng và giường (UC14). Mỗi phòng gắn với một loại trị liệu theo thiết bị;
/// giường là đơn vị được xếp lịch. Giường bận hay rảnh không lưu thành trạng thái
/// mà được suy ra từ lịch hẹn trong từng khung giờ.
/// </summary>
[ApiController]
[Route("api/phong-giuong")]
[Authorize(Roles = Quyen.LeTanHoacQuanLy)]
public class PhongGiuongController(RemedyDbContext db) : ControllerBase
{
    /// <summary>Danh sách phòng kèm giường, số lịch hẹn hôm nay và 7 ngày tới trên từng giường.</summary>
    [HttpGet]
    public async Task<List<PhongDto>> DanhSach()
    {
        var ds = await db.Phong
            .OrderBy(p => p.TenPhong)
            .Select(p => new PhongDto
            {
                MaPhong = p.MaPhong,
                TenPhong = p.TenPhong,
                MaLoai = p.MaLoai,
                TenLoai = p.LoaiTriLieu.TenLoai,
                Giuong = p.Giuong.OrderBy(g => g.TenGiuong).Select(g => new GiuongDto
                {
                    MaGiuong = g.MaGiuong, MaPhong = g.MaPhong, TenGiuong = g.TenGiuong
                }).ToList()
            })
            .ToListAsync();

        var homNay = TienIch.HomNay();
        var den = homNay.AddDays(7);
        var lich = await db.LichHen
            .Where(l => l.NgayHen >= homNay && l.NgayHen <= den && l.TrangThai != TrangThaiLichHen.NoShow)
            .Select(l => new { l.MaGiuong, l.NgayHen })
            .ToListAsync();
        var daCoLich = await db.LichHen.Select(l => l.MaGiuong).Distinct().ToListAsync();
        foreach (var g in ds.SelectMany(p => p.Giuong))
        {
            g.LichHomNay = lich.Count(l => l.MaGiuong == g.MaGiuong && l.NgayHen == homNay);
            g.Lich7NgayToi = lich.Count(l => l.MaGiuong == g.MaGiuong && l.NgayHen > homNay);
            g.DaCoLich = daCoLich.Contains(g.MaGiuong);
        }
        return ds;
    }

    // ------------------------------------------------------------------ phòng
    [HttpPost("phong")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> ThemPhong(PhongRequest rq)
    {
        var ten = await KiemTraPhongAsync(rq, null);
        var p = new Phong { TenPhong = ten, MaLoai = rq.MaLoai };
        db.Phong.Add(p);
        await db.SaveChangesAsync();
        return new ThongBaoDto { Message = $"Đã thêm {ten}. Hãy thêm giường cho phòng để đưa vào xếp lịch." };
    }

    /// <summary>Sửa phòng; đổi loại trị liệu chỉ ảnh hưởng các lịch đặt sau này.</summary>
    [HttpPut("phong/{maPhong:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> SuaPhong(int maPhong, PhongRequest rq)
    {
        var p = await db.Phong.FirstOrDefaultAsync(x => x.MaPhong == maPhong);
        if (p == null) return NotFound(new { message = "Không tìm thấy phòng." });
        var doiLoai = p.MaLoai != rq.MaLoai;
        p.TenPhong = await KiemTraPhongAsync(rq, maPhong);
        p.MaLoai = rq.MaLoai;
        await db.SaveChangesAsync();

        var homNay = TienIch.HomNay();
        var lichCon = doiLoai
            ? await db.LichHen.CountAsync(l => l.Giuong.MaPhong == maPhong && l.NgayHen >= homNay
                                               && l.TrangThai == TrangThaiLichHen.Confirmed)
            : 0;
        return new ThongBaoDto
        {
            Message = lichCon > 0
                ? $"Đã cập nhật {p.TenPhong}. Phòng còn {lichCon} lịch hẹn sắp tới theo loại trị liệu cũ, lễ tân nên kiểm tra lại."
                : $"Đã cập nhật {p.TenPhong}.",
            CanhBao = lichCon > 0
        };
    }

    [HttpDelete("phong/{maPhong:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> XoaPhong(int maPhong)
    {
        var p = await db.Phong.Include(x => x.Giuong).FirstOrDefaultAsync(x => x.MaPhong == maPhong);
        if (p == null) return NotFound(new { message = "Không tìm thấy phòng." });
        if (p.Giuong.Count > 0)
            throw new NghiepVuException("Phòng còn giường, cần xóa các giường trước khi xóa phòng.", StatusCodes.Status409Conflict);
        db.Phong.Remove(p);
        await db.SaveChangesAsync();
        return new ThongBaoDto { Message = $"Đã xóa {p.TenPhong}." };
    }

    // ------------------------------------------------------------------ giường
    [HttpPost("giuong")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> ThemGiuong(GiuongRequest rq)
    {
        var (ten, phong) = await KiemTraGiuongAsync(rq, null);
        db.Giuong.Add(new Giuong { MaPhong = phong.MaPhong, TenGiuong = ten });
        await db.SaveChangesAsync();
        return new ThongBaoDto { Message = $"Đã thêm {ten} vào {phong.TenPhong}. Giường được dùng ngay khi tìm khung trống cho các gói cùng loại trị liệu." };
    }

    [HttpPut("giuong/{maGiuong:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> SuaGiuong(int maGiuong, GiuongRequest rq)
    {
        var g = await db.Giuong.FirstOrDefaultAsync(x => x.MaGiuong == maGiuong);
        if (g == null) return NotFound(new { message = "Không tìm thấy giường." });
        var (ten, phong) = await KiemTraGiuongAsync(rq, maGiuong);
        if (g.MaPhong != phong.MaPhong && await db.LichHen.AnyAsync(l => l.MaGiuong == maGiuong))
            throw new NghiepVuException("Giường đã có lịch hẹn nên không chuyển sang phòng khác được.", StatusCodes.Status409Conflict);
        g.TenGiuong = ten;
        g.MaPhong = phong.MaPhong;
        await db.SaveChangesAsync();
        return new ThongBaoDto { Message = $"Đã cập nhật {ten} ({phong.TenPhong})." };
    }

    /// <summary>Chỉ xóa được giường chưa từng có lịch hẹn, để giữ nguyên lịch sử trị liệu và báo cáo.</summary>
    [HttpDelete("giuong/{maGiuong:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> XoaGiuong(int maGiuong)
    {
        var g = await db.Giuong.Include(x => x.Phong).FirstOrDefaultAsync(x => x.MaGiuong == maGiuong);
        if (g == null) return NotFound(new { message = "Không tìm thấy giường." });
        if (await db.LichHen.AnyAsync(l => l.MaGiuong == maGiuong))
            throw new NghiepVuException("Giường đã có lịch hẹn nên không xóa được (cần giữ lịch sử trị liệu).", StatusCodes.Status409Conflict);
        db.Giuong.Remove(g);
        await db.SaveChangesAsync();
        return new ThongBaoDto { Message = $"Đã xóa {g.TenGiuong} khỏi {g.Phong.TenPhong}." };
    }

    private async Task<string> KiemTraPhongAsync(PhongRequest rq, int? maPhong)
    {
        var ten = TienIch.RongThanhNull(rq.TenPhong) ?? throw new NghiepVuException("Vui lòng nhập tên phòng.");
        if (ten.Length > 50) throw new NghiepVuException("Tên phòng tối đa 50 ký tự.");
        if (!await db.LoaiTriLieu.AnyAsync(l => l.MaLoai == rq.MaLoai))
            throw new NghiepVuException("Vui lòng chọn loại trị liệu của phòng.");
        var boQua = maPhong ?? 0;
        if (await db.Phong.AnyAsync(p => p.TenPhong == ten && p.MaPhong != boQua))
            throw new NghiepVuException($"Tên phòng {ten} đã tồn tại.", StatusCodes.Status409Conflict);
        return ten;
    }

    private async Task<(string Ten, Phong Phong)> KiemTraGiuongAsync(GiuongRequest rq, int? maGiuong)
    {
        var ten = TienIch.RongThanhNull(rq.TenGiuong) ?? throw new NghiepVuException("Vui lòng nhập tên giường.");
        if (ten.Length > 50) throw new NghiepVuException("Tên giường tối đa 50 ký tự.");
        var phong = await db.Phong.FirstOrDefaultAsync(p => p.MaPhong == rq.MaPhong)
                    ?? throw new NghiepVuException("Vui lòng chọn phòng.");
        var boQua = maGiuong ?? 0;
        if (await db.Giuong.AnyAsync(g => g.MaPhong == phong.MaPhong && g.TenGiuong == ten && g.MaGiuong != boQua))
            throw new NghiepVuException($"{phong.TenPhong} đã có {ten}.", StatusCodes.Status409Conflict);
        return (ten, phong);
    }
}
