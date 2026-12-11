using System.Data;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Services;

/// <summary>
/// Đặt lịch hẹn (UC03) và đổi lịch hẹn (UC04).
/// Điều kiện để một khung giờ đặt được (QT1, QT2):
///   - gói đang sử dụng, đã thanh toán và số lịch chưa thực hiện nhỏ hơn số buổi còn lại;
///   - kỹ thuật viên có ca làm việc bao trùm khung giờ;
///   - giường thuộc phòng có cùng loại trị liệu với gói;
///   - không trùng lịch theo kỹ thuật viên, giường và chính bệnh nhân (bỏ qua lịch Không đến).
/// Hai khoảng [BĐ1, KT1) và [BĐ2, KT2) trùng nhau khi BĐ1 &lt; KT2 và BĐ2 &lt; KT1.
/// </summary>
public class DatLichService(RemedyDbContext db)
{
    /// <summary>Tìm khung trống trong 7 ngày kể từ ngày bắt đầu.</summary>
    public const int SoNgayTim = 7;
    /// <summary>Các giờ bắt đầu cách nhau 30 phút, tính từ đầu ca.</summary>
    private const int BuocPhut = 30;
    private const int SoKyTuGhiChuToiDa = 500;

    // ------------------------------------------------------------------ tìm khung trống (UC03, UC04)
    /// <summary>
    /// Các khung giờ còn đặt được cho một gói trong 7 ngày kể từ <paramref name="tuNgay"/>:
    /// mỗi khung gồm giờ bắt đầu, một kỹ thuật viên đang trong ca và một giường đúng loại trị liệu cùng rảnh.
    /// Khi đổi lịch, truyền <paramref name="maLHBoQua"/> để không tính chính lịch đang đổi là lịch bận.
    /// </summary>
    public async Task<List<KhungTrongDto>> TimKhungTrongAsync(int maDKG, DateOnly tuNgay, int? maKTV, int? maLHBoQua)
    {
        var dkg = await db.DangKyGoi.Include(d => d.GoiLieuTrinh)
                      .FirstOrDefaultAsync(d => d.MaDKG == maDKG)
                  ?? throw new NghiepVuException("Không tìm thấy gói đã đăng ký.", StatusCodes.Status404NotFound);
        var thoiLuong = dkg.GoiLieuTrinh.ThoiLuongBuoi;
        var maLoai = dkg.GoiLieuTrinh.MaLoai;

        var homNay = TienIch.HomNay();
        if (tuNgay < homNay) tuNgay = homNay;
        var denNgay = tuNgay.AddDays(SoNgayTim - 1);
        var boQua = maLHBoQua ?? 0;

        // 1. Ca làm việc của các kỹ thuật viên đang làm việc trong khoảng ngày
        var dsCa = await db.CaLamViec
            .Where(c => c.NgayLam >= tuNgay && c.NgayLam <= denNgay
                        && c.KyThuatVien.NhanVien.DangLamViec
                        && c.KyThuatVien.NhanVien.VaiTro == VaiTroNhanVien.KyThuatVien
                        && (maKTV == null || c.MaKTV == maKTV))
            .Select(c => new { c.MaKTV, TenKTV = c.KyThuatVien.NhanVien.HoTen, c.NgayLam, c.GioBatDau, c.GioKetThuc })
            .ToListAsync();

        // 2. Các giường thuộc phòng đúng loại trị liệu của gói
        var dsGiuong = await db.Giuong
            .Where(g => g.Phong.MaLoai == maLoai)
            .OrderBy(g => g.Phong.TenPhong).ThenBy(g => g.TenGiuong)
            .Select(g => new { g.MaGiuong, g.TenGiuong, g.Phong.TenPhong })
            .ToListAsync();
        if (dsGiuong.Count == 0)
            throw new NghiepVuException("Chưa có giường nào thuộc phòng phù hợp với loại trị liệu của gói. Quản lý cần khai báo phòng, giường trước.");

        // 3. Các lịch đã đặt trong khoảng ngày (bỏ qua lịch Không đến và chính lịch đang đổi)
        var dsBan = await db.LichHen
            .Where(l => l.NgayHen >= tuNgay && l.NgayHen <= denNgay
                        && l.TrangThai != TrangThaiLichHen.NoShow && l.MaLH != boQua)
            .Select(l => new { l.NgayHen, l.MaKTV, l.MaGiuong, l.DangKyGoi.MaBN, l.GioBatDau, l.GioKetThuc })
            .ToListAsync();

        bool Ban(IEnumerable<(int Bd, int Kt)> ds, int bd, int kt) => ds.Any(x => x.Bd < kt && bd < x.Kt);

        var ketQua = new List<KhungTrongDto>();
        var phutHienTai = Phut(TienIch.GioHienTai());
        foreach (var ca in dsCa.OrderBy(c => c.NgayLam).ThenBy(c => c.GioBatDau).ThenBy(c => c.TenKTV))
        {
            var lichNgay = dsBan.Where(l => l.NgayHen == ca.NgayLam).ToList();
            var banKtv = lichNgay.Where(l => l.MaKTV == ca.MaKTV).Select(l => (Phut(l.GioBatDau), Phut(l.GioKetThuc))).ToList();
            var banBn = lichNgay.Where(l => l.MaBN == dkg.MaBN).Select(l => (Phut(l.GioBatDau), Phut(l.GioKetThuc))).ToList();

            for (var bd = Phut(ca.GioBatDau); bd + thoiLuong <= Phut(ca.GioKetThuc); bd += BuocPhut)
            {
                var kt = bd + thoiLuong;
                if (ca.NgayLam == homNay && bd < phutHienTai) continue;
                if (Ban(banKtv, bd, kt) || Ban(banBn, bd, kt)) continue;

                var giuong = dsGiuong.FirstOrDefault(g => !Ban(lichNgay.Where(l => l.MaGiuong == g.MaGiuong)
                    .Select(l => (Phut(l.GioBatDau), Phut(l.GioKetThuc))), bd, kt));
                if (giuong == null) continue;

                ketQua.Add(new KhungTrongDto
                {
                    NgayHen = ca.NgayLam,
                    GioBatDau = TuPhut(bd),
                    GioKetThuc = TuPhut(kt),
                    MaKTV = ca.MaKTV,
                    TenKTV = ca.TenKTV,
                    MaGiuong = giuong.MaGiuong,
                    TenGiuong = giuong.TenGiuong,
                    TenPhong = giuong.TenPhong
                });
            }
        }
        return ketQua
            .OrderBy(k => k.NgayHen).ThenBy(k => k.GioBatDau).ThenBy(k => k.TenKTV)
            .ToList();
    }

    // ------------------------------------------------------------------ UC03 - đặt lịch
    public async Task<int> DatLichAsync(DatLichRequest rq, int maNguoiDat)
    {
        KiemTraThoiDiem(rq.NgayHen, rq.GioBatDau);

        // Giao dịch Serializable: hai lễ tân không thể cùng lúc đặt trùng một khung giờ.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var maLeTan = await LayMaLeTanAsync(maNguoiDat);
        var dkg = await db.DangKyGoi.Include(d => d.GoiLieuTrinh)
                      .FirstOrDefaultAsync(d => d.MaDKG == rq.MaDKG)
                  ?? throw new NghiepVuException("Không tìm thấy gói đã đăng ký.", StatusCodes.Status404NotFound);
        if (dkg.TrangThai != TrangThaiGoi.DangSuDung || dkg.SoBuoiConLai <= 0)
            throw new NghiepVuException("Gói này đã hết buổi hoặc đã hoàn thành, không thể đặt thêm lịch.");
        if (!dkg.DaThanhToan)
            throw new NghiepVuException("Gói chưa được xác nhận thanh toán.");

        var soLichChuaThucHien = await DemLichChuaThucHienAsync(dkg.MaDKG);
        if (soLichChuaThucHien >= dkg.SoBuoiConLai)
            throw new NghiepVuException(
                $"Gói còn {dkg.SoBuoiConLai} buổi và đã có {soLichChuaThucHien} lịch hẹn chưa thực hiện, không thể đặt thêm.");

        var gioKetThuc = TinhGioKetThuc(rq.GioBatDau, dkg.GoiLieuTrinh.ThoiLuongBuoi);
        await KiemTraKhungGioAsync(dkg.GoiLieuTrinh.MaLoai, dkg.MaBN, rq.MaKTV, rq.MaGiuong,
            rq.NgayHen, rq.GioBatDau, gioKetThuc, null);

        var lichHen = new LichHen
        {
            MaDKG = dkg.MaDKG,
            MaLeTan = maLeTan,
            MaKTV = rq.MaKTV,
            MaGiuong = rq.MaGiuong,
            NgayHen = rq.NgayHen,
            GioBatDau = rq.GioBatDau,
            GioKetThuc = gioKetThuc,
            TrangThai = TrangThaiLichHen.Confirmed,
            GhiChu = TienIch.RongThanhNull(rq.GhiChu),
            NgayTao = DateTime.Now
        };
        db.LichHen.Add(lichHen);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return lichHen.MaLH;
    }

    // ------------------------------------------------------------------ UC04 - đổi lịch
    /// <summary>
    /// Đổi lịch: chuyển sang ngày giờ, kỹ thuật viên hoặc giường khác; không trừ buổi,
    /// tăng số lần đổi lịch và ghi lịch sử đổi vào ghi chú.
    /// </summary>
    public async Task DoiLichAsync(int maLH, DoiLichRequest rq, string tenNguoiDoi)
    {
        var lyDo = TienIch.RongThanhNull(rq.LyDo)
                   ?? throw new NghiepVuException("Vui lòng nhập lý do đổi lịch.");
        KiemTraThoiDiem(rq.NgayHen, rq.GioBatDau);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var lichHen = await db.LichHen
                          .Include(l => l.DangKyGoi).ThenInclude(d => d.GoiLieuTrinh)
                          .FirstOrDefaultAsync(l => l.MaLH == maLH)
                      ?? throw new NghiepVuException("Không tìm thấy lịch hẹn.", StatusCodes.Status404NotFound);
        if (lichHen.TrangThai != TrangThaiLichHen.Confirmed)
            throw new NghiepVuException("Chỉ đổi được lịch hẹn ở trạng thái Đã xác nhận (bệnh nhân chưa check-in).");

        var goi = lichHen.DangKyGoi.GoiLieuTrinh;
        var gioKetThuc = TinhGioKetThuc(rq.GioBatDau, goi.ThoiLuongBuoi);
        await KiemTraKhungGioAsync(goi.MaLoai, lichHen.DangKyGoi.MaBN, rq.MaKTV, rq.MaGiuong,
            rq.NgayHen, rq.GioBatDau, gioKetThuc, lichHen.MaLH);

        // Ghi lịch sử đổi lịch vào cột GhiChu, mỗi lần một dòng:
        // [Đổi lịch|người đổi|ngày cũ|giờ cũ|ngày mới|giờ mới] lý do
        var nguoiDoi = tenNguoiDoi.Replace('|', '/');
        var dong = $"[Đổi lịch|{nguoiDoi}|{lichHen.NgayHen:yyyy-MM-dd}|{TienIch.Gio(lichHen.GioBatDau)}|" +
                   $"{rq.NgayHen:yyyy-MM-dd}|{TienIch.Gio(rq.GioBatDau)}] {lyDo}";
        lichHen.GhiChu = NoiGhiChu(lichHen.GhiChu, dong);

        lichHen.NgayHen = rq.NgayHen;
        lichHen.GioBatDau = rq.GioBatDau;
        lichHen.GioKetThuc = gioKetThuc;
        lichHen.MaKTV = rq.MaKTV;
        lichHen.MaGiuong = rq.MaGiuong;
        lichHen.SoLanDoiLich += 1;
        // Không thay đổi SoBuoiConLai: đổi lịch không trừ buổi.

        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    // ------------------------------------------------------------------ dùng chung
    /// <summary>Kiểm tra lại một khung giờ ngay trước khi lưu (trong giao dịch).</summary>
    private async Task KiemTraKhungGioAsync(int maLoai, int maBN, int maKTV, int maGiuong,
        DateOnly ngay, TimeOnly gioBatDau, TimeOnly gioKetThuc, int? maLHBoQua)
    {
        var ktv = await db.KyThuatVien.Include(k => k.NhanVien).FirstOrDefaultAsync(k => k.MaNV == maKTV);
        if (ktv == null || ktv.NhanVien.VaiTro != VaiTroNhanVien.KyThuatVien)
            throw new NghiepVuException("Vui lòng chọn kỹ thuật viên.");
        if (!ktv.NhanVien.DangLamViec)
            throw new NghiepVuException($"Kỹ thuật viên {ktv.NhanVien.HoTen} đã nghỉ việc.");

        var trongCa = await db.CaLamViec.AnyAsync(c => c.MaKTV == maKTV && c.NgayLam == ngay
                                                      && c.GioBatDau <= gioBatDau && gioKetThuc <= c.GioKetThuc);
        if (!trongCa)
            throw new NghiepVuException(
                $"Kỹ thuật viên {ktv.NhanVien.HoTen} không có ca làm việc bao trùm khung {TienIch.Gio(gioBatDau)}-{TienIch.Gio(gioKetThuc)} ngày {TienIch.Ngay(ngay)}.",
                StatusCodes.Status409Conflict);

        var giuong = await db.Giuong.Include(g => g.Phong).FirstOrDefaultAsync(g => g.MaGiuong == maGiuong)
                     ?? throw new NghiepVuException("Vui lòng chọn giường.");
        if (giuong.Phong.MaLoai != maLoai)
            throw new NghiepVuException($"{giuong.Phong.TenPhong} không trang bị cho loại trị liệu của gói này, vui lòng chọn giường khác.");

        var trung = await TimLichTrungAsync(ngay, gioBatDau, gioKetThuc, maKTV, maGiuong, maBN, maLHBoQua);
        if (trung.Count > 0) throw new TrungLichException(MoTaTrung(trung), trung);
    }

    /// <summary>Tìm lịch giao thoa theo kỹ thuật viên, giường hoặc chính bệnh nhân đó.</summary>
    private async Task<List<LichTrungDto>> TimLichTrungAsync(DateOnly ngay, TimeOnly gioBatDau, TimeOnly gioKetThuc,
        int maKTV, int maGiuong, int maBN, int? maLHBoQua)
    {
        var boQua = maLHBoQua ?? 0;
        var ds = await db.LichHen
            .Where(l => l.NgayHen == ngay
                        && l.TrangThai != TrangThaiLichHen.NoShow
                        && l.MaLH != boQua
                        && (l.MaKTV == maKTV || l.MaGiuong == maGiuong || l.DangKyGoi.MaBN == maBN)
                        && l.GioBatDau < gioKetThuc && gioBatDau < l.GioKetThuc)
            .Select(l => new
            {
                l.MaLH, l.MaKTV, l.MaGiuong, l.DangKyGoi.MaBN,
                TenBN = l.DangKyGoi.BenhNhan.HoTen,
                TenKTV = l.KyThuatVien.NhanVien.HoTen,
                TenGiuong = l.Giuong.Phong.TenPhong + " - " + l.Giuong.TenGiuong,
                l.GioBatDau, l.GioKetThuc
            })
            .ToListAsync();

        return ds.Select(l => new LichTrungDto
        {
            MaLH = l.MaLH,
            TenBN = l.TenBN,
            TenKTV = l.TenKTV,
            TenGiuong = l.TenGiuong,
            GioBatDau = l.GioBatDau,
            GioKetThuc = l.GioKetThuc,
            TrungKTV = l.MaKTV == maKTV,
            TrungGiuong = l.MaGiuong == maGiuong,
            TrungBenhNhan = l.MaBN == maBN
        }).ToList();
    }

    private static string MoTaTrung(List<LichTrungDto> trung)
    {
        var phan = new List<string>();
        var k = trung.FirstOrDefault(t => t.TrungKTV);
        if (k != null) phan.Add($"kỹ thuật viên {k.TenKTV} đã có lịch {TienIch.Gio(k.GioBatDau)}-{TienIch.Gio(k.GioKetThuc)}");
        var g = trung.FirstOrDefault(t => t.TrungGiuong);
        if (g != null) phan.Add($"{g.TenGiuong} đã có lịch {TienIch.Gio(g.GioBatDau)}-{TienIch.Gio(g.GioKetThuc)}");
        var b = trung.FirstOrDefault(t => t.TrungBenhNhan);
        if (b != null) phan.Add($"bệnh nhân đã có lịch khác {TienIch.Gio(b.GioBatDau)}-{TienIch.Gio(b.GioKetThuc)}");
        return "Khung giờ vừa được đặt hoặc bị trùng: " + string.Join("; ", phan) + ". Vui lòng chọn khung khác.";
    }

    /// <summary>Số lịch đã đặt nhưng chưa thực hiện của một gói (Đã xác nhận, Đã check-in).</summary>
    private Task<int> DemLichChuaThucHienAsync(int maDKG) =>
        db.LichHen.CountAsync(l => l.MaDKG == maDKG
                                   && (l.TrangThai == TrangThaiLichHen.Confirmed
                                       || l.TrangThai == TrangThaiLichHen.CheckedIn));

    /// <summary>Người đặt lịch phải có dòng trong bảng LeTan (lễ tân hoặc quản lý kiêm lễ tân).</summary>
    private async Task<int> LayMaLeTanAsync(int maNV)
    {
        if (!await db.LeTan.AnyAsync(l => l.MaNV == maNV))
            throw new NghiepVuException("Tài khoản của bạn chưa được khai báo là lễ tân nên không thể đặt lịch.",
                StatusCodes.Status403Forbidden);
        return maNV;
    }

    /// <summary>Giờ kết thúc = giờ bắt đầu + thời lượng một buổi của gói.</summary>
    private static TimeOnly TinhGioKetThuc(TimeOnly gioBatDau, int thoiLuongPhut)
    {
        var ketThuc = gioBatDau.ToTimeSpan() + TimeSpan.FromMinutes(thoiLuongPhut);
        if (ketThuc >= TimeSpan.FromDays(1))
            throw new NghiepVuException("Buổi trị liệu phải kết thúc trong ngày, vui lòng chọn giờ bắt đầu sớm hơn.");
        return TimeOnly.FromTimeSpan(ketThuc);
    }

    private static void KiemTraThoiDiem(DateOnly ngay, TimeOnly gioBatDau)
    {
        var homNay = TienIch.HomNay();
        if (ngay < homNay)
            throw new NghiepVuException("Không thể đặt lịch vào ngày đã qua.");
        if (ngay == homNay && gioBatDau.ToTimeSpan() < TienIch.GioHienTai().ToTimeSpan() - TimeSpan.FromMinutes(15))
            throw new NghiepVuException("Không thể đặt lịch vào giờ đã qua.");
    }

    private static int Phut(TimeOnly t) => t.Hour * 60 + t.Minute;
    private static TimeOnly TuPhut(int phut) => new(phut / 60, phut % 60);

    private static string NoiGhiChu(string? cu, string dong)
    {
        var ghiChu = string.IsNullOrWhiteSpace(cu) ? dong : cu + "\n" + dong;
        // Giữ trong giới hạn nvarchar(500): bỏ bớt các dòng cũ nhất
        while (ghiChu.Length > SoKyTuGhiChuToiDa && ghiChu.Contains('\n'))
            ghiChu = ghiChu[(ghiChu.IndexOf('\n') + 1)..];
        return ghiChu.Length > SoKyTuGhiChuToiDa ? ghiChu[..SoKyTuGhiChuToiDa] : ghiChu;
    }
}
