using Remedy.Api.Dtos;
using Remedy.Api.Entities;

namespace Remedy.Api.Services;

/// <summary>Phép chiếu dùng chung: lịch hẹn → LichHenDto (EF Core dịch thành một câu SELECT có JOIN).</summary>
public static class LichHenTruyVan
{
    public static IQueryable<LichHenDto> ChieuDto(this IQueryable<LichHen> q) => q.Select(l => new LichHenDto
    {
        MaLH = l.MaLH,
        MaDKG = l.MaDKG,
        MaBN = l.DangKyGoi.MaBN,
        TenBN = l.DangKyGoi.BenhNhan.HoTen,
        SdtBN = l.DangKyGoi.BenhNhan.SoDienThoai,
        GioiTinhBN = l.DangKyGoi.BenhNhan.GioiTinh,
        NgaySinhBN = l.DangKyGoi.BenhNhan.NgaySinh,
        MaGoi = l.DangKyGoi.MaGoi,
        TenGoi = l.DangKyGoi.GoiLieuTrinh.TenGoi,
        ThoiLuongBuoi = l.DangKyGoi.GoiLieuTrinh.ThoiLuongBuoi,
        TongSoBuoi = l.DangKyGoi.SoBuoiConLai + l.DangKyGoi.LichHen.Count(x =>
            x.TrangThai == TrangThaiLichHen.Completed || x.TrangThai == TrangThaiLichHen.NoShow),
        SoBuoiConLai = l.DangKyGoi.SoBuoiConLai,
        BuoiSo = l.DangKyGoi.LichHen.Count(x =>
            x.NgayHen < l.NgayHen || (x.NgayHen == l.NgayHen && x.GioBatDau <= l.GioBatDau)),
        MaKTV = l.MaKTV,
        TenKTV = l.KyThuatVien.NhanVien.HoTen,
        MaGiuong = l.MaGiuong,
        TenGiuong = l.Giuong.TenGiuong,
        TenPhong = l.Giuong.Phong.TenPhong,
        TenLeTan = l.LeTan.NhanVien.HoTen,
        NgayHen = l.NgayHen,
        GioBatDau = l.GioBatDau,
        GioKetThuc = l.GioKetThuc,
        TrangThai = l.TrangThai,
        ThoiDiemCheckIn = l.ThoiDiemCheckIn,
        GioKTThucTe = l.GioKTThucTe,
        MucDoDau = l.MucDoDau,
        KetQuaBuoi = l.KetQuaBuoi,
        SoLanDoiLich = l.SoLanDoiLich,
        GhiChu = l.GhiChu
    });

    public static IQueryable<DangKyGoiDto> ChieuDto(this IQueryable<DangKyGoi> q) => q.Select(d => new DangKyGoiDto
    {
        MaDKG = d.MaDKG,
        MaBN = d.MaBN,
        MaGoi = d.MaGoi,
        TenGoi = d.GoiLieuTrinh.TenGoi,
        MaLoai = d.GoiLieuTrinh.MaLoai,
        TenLoai = d.GoiLieuTrinh.LoaiTriLieu.TenLoai,
        ThoiLuongBuoi = d.GoiLieuTrinh.ThoiLuongBuoi,
        GiaDangKy = d.GiaDangKy,
        NgayDangKy = d.NgayDangKy,
        TenLeTan = d.LeTan.NhanVien.HoTen,
        TongSoBuoi = d.SoBuoiConLai + d.LichHen.Count(x =>
            x.TrangThai == TrangThaiLichHen.Completed || x.TrangThai == TrangThaiLichHen.NoShow),
        SoBuoiConLai = d.SoBuoiConLai,
        SoLichChuaThucHien = d.LichHen.Count(x =>
            x.TrangThai == TrangThaiLichHen.Confirmed || x.TrangThai == TrangThaiLichHen.CheckedIn),
        DaThanhToan = d.DaThanhToan,
        TrangThai = d.TrangThai
    });
}
