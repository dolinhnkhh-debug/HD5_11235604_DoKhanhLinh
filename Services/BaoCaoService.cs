using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Services;

/// <summary>
/// Tổng hợp số liệu cho báo cáo thống kê (UC15). Dữ liệu được lấy theo kỳ (ngày hẹn)
/// rồi gom nhóm trong bộ nhớ - quy mô một phòng khám chỉ vài trăm lịch hẹn mỗi tháng.
/// </summary>
public class BaoCaoService(RemedyDbContext db)
{
    public async Task<BaoCaoTongHopDto> TongHopAsync(DateOnly tuNgay, DateOnly denNgay, int? maKTV)
    {
        if (denNgay < tuNgay)
            throw new NghiepVuException("Ngày kết thúc phải sau ngày bắt đầu của kỳ báo cáo.");
        if (denNgay.DayNumber - tuNgay.DayNumber > 366)
            throw new NghiepVuException("Kỳ báo cáo tối đa một năm.");

        var lich = await db.LichHen
            .Where(l => l.NgayHen >= tuNgay && l.NgayHen <= denNgay && (maKTV == null || l.MaKTV == maKTV))
            .Select(l => new
            {
                l.MaLH, l.MaDKG, l.MaKTV, l.NgayHen, l.GioBatDau, l.GioKetThuc,
                l.GioKTThucTe, l.TrangThai, l.SoLanDoiLich,
                l.DangKyGoi.MaBN,
                TenBN = l.DangKyGoi.BenhNhan.HoTen,
                SdtBN = l.DangKyGoi.BenhNhan.SoDienThoai,
                l.DangKyGoi.GoiLieuTrinh.TenGoi,
                TenKTV = l.KyThuatVien.NhanVien.HoTen,
                l.DangKyGoi.SoBuoiConLai
            })
            .ToListAsync();

        var hoanThanh = lich.Where(l => l.TrangThai == TrangThaiLichHen.Completed).ToList();
        var khongDen = lich.Where(l => l.TrangThai == TrangThaiLichHen.NoShow).ToList();
        var tong = hoanThanh.Count + khongDen.Count;   // Tổng lịch hẹn = Hoàn thành + Không đến

        // ---- theo tuần (tuần bắt đầu từ thứ Hai)
        var theoTuan = new List<BaoCaoTuanDto>();
        var dauTuan = ThuHai(tuNgay);
        while (dauTuan <= denNgay)
        {
            var tu = dauTuan < tuNgay ? tuNgay : dauTuan;
            var cuoiTuan = dauTuan.AddDays(6);
            var den = cuoiTuan > denNgay ? denNgay : cuoiTuan;
            var trongTuan = lich.Where(l => l.NgayHen >= tu && l.NgayHen <= den).ToList();
            theoTuan.Add(new BaoCaoTuanDto
            {
                TuNgay = tu,
                DenNgay = den,
                HoanThanh = trongTuan.Count(l => l.TrangThai == TrangThaiLichHen.Completed),
                KhongDen = trongTuan.Count(l => l.TrangThai == TrangThaiLichHen.NoShow),
                LuotDoiLich = trongTuan.Sum(l => l.SoLanDoiLich)
            });
            dauTuan = dauTuan.AddDays(7);
        }

        // ---- theo kỹ thuật viên
        var dsKtv = await db.KyThuatVien
            .Where(k => k.NhanVien.VaiTro == VaiTroNhanVien.KyThuatVien && (maKTV == null || k.MaNV == maKTV))
            .Select(k => new { k.MaNV, k.NhanVien.HoTen, k.ChuyenMon, k.NhanVien.DangLamViec })
            .ToListAsync();
        var theoKtv = dsKtv
            .Select(k => new BaoCaoKtvDto
            {
                MaNV = k.MaNV,
                HoTen = k.HoTen,
                ChuyenMon = k.ChuyenMon,
                HoanThanh = hoanThanh.Count(l => l.MaKTV == k.MaNV),
                KhongDen = khongDen.Count(l => l.MaKTV == k.MaNV),
                GioTriLieu = Math.Round(hoanThanh.Where(l => l.MaKTV == k.MaNV)
                    .Sum(l => SoPhut(l.GioBatDau, l.GioKTThucTe ?? l.GioKetThuc)) / 60.0, 1),
                // KTV đã nghỉ việc chỉ hiện nếu có số liệu trong kỳ
            })
            .Where(k => k.HoanThanh + k.KhongDen > 0 || dsKtv.First(x => x.MaNV == k.MaNV).DangLamViec)
            .OrderBy(k => k.MaNV)
            .ToList();

        // ---- doanh thu bán gói: lượt đăng ký đã thanh toán trong kỳ, tính theo giá tại thời điểm mua (GiaDangKy)
        var dangKy = await db.DangKyGoi
            .Where(d => d.NgayDangKy >= tuNgay && d.NgayDangKy <= denNgay && d.DaThanhToan)
            .Select(d => new { d.MaGoi, d.GoiLieuTrinh.TenGoi, d.GoiLieuTrinh.SoBuoi, d.GiaDangKy })
            .ToListAsync();
        var theoGoi = dangKy
            .GroupBy(d => new { d.MaGoi, d.TenGoi, d.SoBuoi, d.GiaDangKy })
            .Select(g => new BaoCaoGoiDto
            {
                MaGoi = g.Key.MaGoi,
                TenGoi = g.Key.TenGoi,
                SoBuoi = g.Key.SoBuoi,
                DonGia = g.Key.GiaDangKy,
                LuotDangKy = g.Count(),
                DoanhThu = g.Key.GiaDangKy * g.Count()
            })
            .OrderByDescending(g => g.DoanhThu)
            .ToList();

        // ---- danh sách không đến (BC04)
        var maDkgKhongDen = khongDen.Select(l => l.MaDKG).Distinct().ToList();
        var daTru = await db.LichHen
            .Where(l => maDkgKhongDen.Contains(l.MaDKG)
                        && (l.TrangThai == TrangThaiLichHen.Completed || l.TrangThai == TrangThaiLichHen.NoShow))
            .Select(l => new { l.MaDKG, l.NgayHen, l.GioBatDau })
            .ToListAsync();
        var lanThu = new Dictionary<int, int>();
        var dsKhongDen = new List<BaoCaoKhongDenDto>();
        foreach (var l in khongDen.OrderBy(l => l.NgayHen).ThenBy(l => l.GioBatDau))
        {
            lanThu[l.MaBN] = lanThu.GetValueOrDefault(l.MaBN) + 1;
            // Số buổi còn lại ngay sau lần trừ này = còn lại hiện tại + số buổi bị trừ sau đó
            var truSauDo = daTru.Count(x => x.MaDKG == l.MaDKG &&
                (x.NgayHen > l.NgayHen || (x.NgayHen == l.NgayHen && x.GioBatDau > l.GioBatDau)));
            dsKhongDen.Add(new BaoCaoKhongDenDto
            {
                MaLH = l.MaLH,
                NgayHen = l.NgayHen,
                GioBatDau = l.GioBatDau,
                MaBN = l.MaBN,
                TenBN = l.TenBN,
                SdtBN = l.SdtBN,
                TenGoi = l.TenGoi,
                TenKTV = l.TenKTV,
                BuoiConLaiSauKhiTru = l.SoBuoiConLai + truSauDo,
                LanKhongDenTrongKy = lanThu[l.MaBN]
            });
        }

        var tenKtv = maKTV == null ? "Tất cả"
            : dsKtv.FirstOrDefault(k => k.MaNV == maKTV)?.HoTen ?? "Không xác định";

        return new BaoCaoTongHopDto
        {
            TuNgay = tuNgay,
            DenNgay = denNgay,
            MaKTV = maKTV,
            TenKTV = tenKtv,
            SoTuan = (int)Math.Ceiling((denNgay.DayNumber - tuNgay.DayNumber + 1) / 7.0),
            TongLichHen = tong,
            HoanThanh = hoanThanh.Count,
            KhongDen = khongDen.Count,
            TyLeKhongDen = tong == 0 ? 0 : Math.Round((double)khongDen.Count / tong, 4),
            LuotDoiLich = lich.Sum(l => l.SoLanDoiLich),
            DoanhThu = theoGoi.Sum(g => g.DoanhThu),
            LuotDangKy = theoGoi.Sum(g => g.LuotDangKy),
            TheoTuan = theoTuan,
            TheoKTV = theoKtv,
            TheoGoi = theoGoi,
            DanhSachKhongDen = dsKhongDen
        };
    }

    private static DateOnly ThuHai(DateOnly d)
    {
        var lech = ((int)d.DayOfWeek + 6) % 7;   // Thứ Hai = 0 … Chủ nhật = 6
        return d.AddDays(-lech);
    }

    private static int SoPhut(TimeOnly batDau, TimeOnly ketThuc) =>
        Math.Max(0, (int)(ketThuc.ToTimeSpan() - batDau.ToTimeSpan()).TotalMinutes);
}
