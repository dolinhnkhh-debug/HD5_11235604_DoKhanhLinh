using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Controllers;

/// <summary>
/// Xếp ca làm việc cho kỹ thuật viên (UC11). Ca làm việc là đầu vào khi tìm khung trống:
/// kỹ thuật viên chỉ được xếp lịch hẹn trong thời gian có ca.
/// </summary>
[ApiController]
[Route("api/ca-lam-viec")]
[Authorize]
public class CaLamViecController(RemedyDbContext db) : ControllerBase
{
    /// <summary>Giờ mở cửa của phòng khám: ca phải nằm trong khoảng này.</summary>
    private static readonly TimeOnly GioMoCua = new(7, 0);
    private static readonly TimeOnly GioDongCua = new(20, 0);

    /// <summary>Bảng ca theo khoảng ngày (mặc định một tuần), kèm số lịch hẹn còn hiệu lực trong mỗi ca.</summary>
    [HttpGet]
    [Authorize(Roles = Quyen.LeTanHoacQuanLy)]
    public async Task<List<CaLamViecDto>> DanhSach(DateOnly tuNgay, DateOnly? denNgay, int? maKTV)
    {
        var den = denNgay ?? tuNgay.AddDays(6);
        var ds = await db.CaLamViec
            .Where(c => c.NgayLam >= tuNgay && c.NgayLam <= den && (maKTV == null || c.MaKTV == maKTV))
            .OrderBy(c => c.NgayLam).ThenBy(c => c.MaKTV).ThenBy(c => c.GioBatDau)
            .Select(c => new CaLamViecDto
            {
                MaCa = c.MaCa,
                MaKTV = c.MaKTV,
                TenKTV = c.KyThuatVien.NhanVien.HoTen,
                NgayLam = c.NgayLam,
                GioBatDau = c.GioBatDau,
                GioKetThuc = c.GioKetThuc
            })
            .ToListAsync();
        if (ds.Count == 0) return ds;

        var lich = await db.LichHen
            .Where(l => l.NgayHen >= tuNgay && l.NgayHen <= den
                        && (l.TrangThai == TrangThaiLichHen.Confirmed || l.TrangThai == TrangThaiLichHen.CheckedIn))
            .Select(l => new { l.MaKTV, l.NgayHen, l.GioBatDau, l.GioKetThuc })
            .ToListAsync();
        foreach (var ca in ds)
            ca.SoLichHen = lich.Count(l => l.MaKTV == ca.MaKTV && l.NgayHen == ca.NgayLam
                                           && l.GioBatDau < ca.GioKetThuc && ca.GioBatDau < l.GioKetThuc);
        return ds;
    }

    /// <summary>Ca làm việc của kỹ thuật viên đang đăng nhập trong một ngày (UC09).</summary>
    [HttpGet("cua-toi")]
    [Authorize(Roles = Quyen.KyThuatVien)]
    public Task<List<CaLamViecDto>> CuaToi(DateOnly? ngay)
    {
        var d = ngay ?? TienIch.HomNay();
        var maKTV = User.MaNV();
        return db.CaLamViec
            .Where(c => c.MaKTV == maKTV && c.NgayLam == d)
            .OrderBy(c => c.GioBatDau)
            .Select(c => new CaLamViecDto
            {
                MaCa = c.MaCa, MaKTV = c.MaKTV, TenKTV = c.KyThuatVien.NhanVien.HoTen,
                NgayLam = c.NgayLam, GioBatDau = c.GioBatDau, GioKetThuc = c.GioKetThuc
            })
            .ToListAsync();
    }

    [HttpPost]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<CaLamViecDto>> Them(CaLamViecRequest rq)
    {
        var ktv = await db.KyThuatVien.Include(k => k.NhanVien).FirstOrDefaultAsync(k => k.MaNV == rq.MaKTV);
        if (ktv == null || ktv.NhanVien.VaiTro != VaiTroNhanVien.KyThuatVien)
            throw new NghiepVuException("Vui lòng chọn kỹ thuật viên.");
        if (!ktv.NhanVien.DangLamViec)
            throw new NghiepVuException($"Kỹ thuật viên {ktv.NhanVien.HoTen} đã nghỉ việc.");
        await KiemTraCaAsync(rq.MaKTV, rq.NgayLam, rq.GioBatDau, rq.GioKetThuc);

        var ca = new CaLamViec { MaKTV = rq.MaKTV, NgayLam = rq.NgayLam, GioBatDau = rq.GioBatDau, GioKetThuc = rq.GioKetThuc };
        db.CaLamViec.Add(ca);
        await db.SaveChangesAsync();
        return new CaLamViecDto
        {
            MaCa = ca.MaCa, MaKTV = ca.MaKTV, TenKTV = ktv.NhanVien.HoTen,
            NgayLam = ca.NgayLam, GioBatDau = ca.GioBatDau, GioKetThuc = ca.GioKetThuc
        };
    }

    /// <summary>
    /// Xóa ca: chỉ xóa được khi trong ca không còn lịch hẹn nào còn hiệu lực,
    /// để không có lịch hẹn nằm ngoài ca làm việc của kỹ thuật viên.
    /// </summary>
    [HttpDelete("{maCa:int}")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> Xoa(int maCa)
    {
        var ca = await db.CaLamViec.Include(c => c.KyThuatVien).ThenInclude(k => k.NhanVien)
            .FirstOrDefaultAsync(c => c.MaCa == maCa);
        if (ca == null) return NotFound(new { message = "Không tìm thấy ca làm việc." });

        var lichTrongCa = await db.LichHen
            .Where(l => l.MaKTV == ca.MaKTV && l.NgayHen == ca.NgayLam
                        && (l.TrangThai == TrangThaiLichHen.Confirmed || l.TrangThai == TrangThaiLichHen.CheckedIn)
                        && l.GioBatDau < ca.GioKetThuc && ca.GioBatDau < l.GioKetThuc)
            .OrderBy(l => l.GioBatDau)
            .Select(l => new { l.GioBatDau, TenBN = l.DangKyGoi.BenhNhan.HoTen })
            .ToListAsync();
        if (lichTrongCa.Count > 0)
            throw new NghiepVuException(
                $"Ca còn {lichTrongCa.Count} lịch hẹn ({string.Join(", ", lichTrongCa.Select(l => TienIch.Gio(l.GioBatDau) + " " + l.TenBN))}). " +
                "Lễ tân cần đổi các lịch này sang kỹ thuật viên hoặc thời gian khác trước khi xóa ca.",
                StatusCodes.Status409Conflict);

        db.CaLamViec.Remove(ca);
        await db.SaveChangesAsync();
        return new ThongBaoDto
        {
            Message = $"Đã xóa ca {TienIch.Gio(ca.GioBatDau)}-{TienIch.Gio(ca.GioKetThuc)} ngày {TienIch.Ngay(ca.NgayLam)} của {ca.KyThuatVien.NhanVien.HoTen}."
        };
    }

    /// <summary>Sao chép các ca của tuần trước sang tuần bắt đầu từ TuNgay, bỏ qua ca bị trùng hoặc của KTV đã nghỉ.</summary>
    [HttpPost("sao-chep-tuan")]
    [Authorize(Roles = Quyen.QuanLy)]
    public async Task<ActionResult<ThongBaoDto>> SaoChepTuan(SaoChepTuanRequest rq)
    {
        var tuNgay = rq.TuNgay;
        if (tuNgay.AddDays(6) < TienIch.HomNay())
            throw new NghiepVuException("Không thể xếp ca cho tuần đã qua.");
        var nguon = await db.CaLamViec
            .Where(c => c.NgayLam >= tuNgay.AddDays(-7) && c.NgayLam < tuNgay && c.KyThuatVien.NhanVien.DangLamViec)
            .ToListAsync();
        var daCo = await db.CaLamViec
            .Where(c => c.NgayLam >= tuNgay && c.NgayLam <= tuNgay.AddDays(6))
            .ToListAsync();

        var homNay = TienIch.HomNay();
        int them = 0, boQua = 0;
        foreach (var c in nguon)
        {
            var ngayMoi = c.NgayLam.AddDays(7);
            var trung = daCo.Any(x => x.MaKTV == c.MaKTV && x.NgayLam == ngayMoi
                                      && x.GioBatDau < c.GioKetThuc && c.GioBatDau < x.GioKetThuc);
            if (trung || ngayMoi < homNay) { boQua++; continue; }
            var moi = new CaLamViec { MaKTV = c.MaKTV, NgayLam = ngayMoi, GioBatDau = c.GioBatDau, GioKetThuc = c.GioKetThuc };
            db.CaLamViec.Add(moi);
            daCo.Add(moi);
            them++;
        }
        await db.SaveChangesAsync();
        return new ThongBaoDto
        {
            Message = them == 0
                ? "Không có ca nào được sao chép (tuần trước chưa có ca hoặc các ca đã tồn tại)."
                : $"Đã sao chép {them} ca từ tuần trước." + (boQua > 0 ? $" Bỏ qua {boQua} ca bị trùng hoặc đã qua." : ""),
            CanhBao = them == 0
        };
    }

    private async Task KiemTraCaAsync(int maKTV, DateOnly ngay, TimeOnly bd, TimeOnly kt)
    {
        if (ngay < TienIch.HomNay())
            throw new NghiepVuException("Không thể xếp ca cho ngày đã qua.");
        if (kt <= bd)
            throw new NghiepVuException("Giờ kết thúc ca phải sau giờ bắt đầu.");
        if (bd < GioMoCua || kt > GioDongCua)
            throw new NghiepVuException($"Ca phải nằm trong giờ mở cửa {TienIch.Gio(GioMoCua)}-{TienIch.Gio(GioDongCua)}.");
        if ((kt.ToTimeSpan() - bd.ToTimeSpan()).TotalMinutes < 60)
            throw new NghiepVuException("Ca làm việc tối thiểu 60 phút.");
        var trung = await db.CaLamViec.FirstOrDefaultAsync(c => c.MaKTV == maKTV && c.NgayLam == ngay
                                                                && c.GioBatDau < kt && bd < c.GioKetThuc);
        if (trung != null)
            throw new NghiepVuException(
                $"Kỹ thuật viên đã có ca {TienIch.Gio(trung.GioBatDau)}-{TienIch.Gio(trung.GioKetThuc)} giao với ca mới.",
                StatusCodes.Status409Conflict);
    }
}
