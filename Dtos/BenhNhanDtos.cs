namespace Remedy.Api.Dtos;

public class BenhNhanTomTatDto
{
    public int MaBN { get; init; }
    public string HoTen { get; init; } = "";
    public string SoDienThoai { get; init; } = "";
    public string? GioiTinh { get; init; }
    public DateOnly? NgaySinh { get; init; }
    public string? GoiDangDung { get; set; }
    public int? SoBuoiConLai { get; set; }
    public int? TongSoBuoi { get; set; }
    public DateOnly? NgayHenToi { get; set; }
    public TimeOnly? GioHenToi { get; set; }
}

public class BenhNhanChiTietDto
{
    public int MaBN { get; init; }
    public string HoTen { get; init; } = "";
    public string SoDienThoai { get; init; } = "";
    public DateOnly? NgaySinh { get; init; }
    public string? GioiTinh { get; init; }
    public string? DiaChi { get; init; }
    public string? GhiChu { get; init; }
    /// <summary>Ngày đăng ký gói đầu tiên (thay cho ngày tạo hồ sơ, vì hồ sơ được tạo cùng lúc mua gói).</summary>
    public DateOnly? NgayDangKyDau { get; init; }
    public List<DangKyGoiDto> Goi { get; set; } = [];
    public List<LichHenDto> BuoiGanDay { get; set; } = [];
    public List<LichHenDto> LichSapToi { get; set; } = [];
}

public class BenhNhanRequest
{
    public string? HoTen { get; set; }
    public string? SoDienThoai { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? DiaChi { get; set; }
    public string? GhiChu { get; set; }
}

// ----- Đăng ký bệnh nhân và mua gói (UC02)
public class DangKyGoiDto
{
    public int MaDKG { get; init; }
    public int MaBN { get; init; }
    public int MaGoi { get; init; }
    public string TenGoi { get; init; } = "";
    public int MaLoai { get; init; }
    public string TenLoai { get; init; } = "";
    public int ThoiLuongBuoi { get; init; }
    /// <summary>Giá tại thời điểm mua.</summary>
    public decimal GiaDangKy { get; init; }
    public DateOnly NgayDangKy { get; init; }
    public string TenLeTan { get; init; } = "";
    /// <summary>Tổng số buổi = số buổi còn lại + số buổi đã trừ (hoàn thành hoặc không đến).</summary>
    public int TongSoBuoi { get; init; }
    public int SoBuoiConLai { get; init; }
    /// <summary>Số lịch đã đặt nhưng chưa thực hiện (Đã xác nhận, Đã check-in).</summary>
    public int SoLichChuaThucHien { get; init; }
    /// <summary>Buổi thứ mấy sẽ được đặt tiếp theo, ví dụ 6 trong "buổi 6/10".</summary>
    public int BuoiCanDat => TongSoBuoi - SoBuoiConLai + SoLichChuaThucHien + 1;
    /// <summary>Còn đặt thêm được lịch khi số lịch chưa thực hiện nhỏ hơn số buổi còn lại.</summary>
    public bool ConDatDuoc => TrangThai == 1 && DaThanhToan && SoLichChuaThucHien < SoBuoiConLai;
    public bool DaThanhToan { get; init; }
    public byte TrangThai { get; init; }
}

/// <summary>Đăng ký gói: bệnh nhân cũ (MaBN) hoặc bệnh nhân mới (BenhNhanMoi) - hồ sơ mới chỉ được lưu khi xác nhận.</summary>
public class DangKyGoiRequest
{
    public int? MaBN { get; set; }
    public BenhNhanRequest? BenhNhanMoi { get; set; }
    public int MaGoi { get; set; }
    public bool DaThanhToan { get; set; }
}

public class DangKyGoiKetQuaDto
{
    public int MaBN { get; init; }
    public string HoTen { get; init; } = "";
    public bool BenhNhanMoi { get; init; }
    public DangKyGoiDto DangKy { get; init; } = null!;
}
