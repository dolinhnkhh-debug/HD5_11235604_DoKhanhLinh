namespace Remedy.Api.Dtos;

// ----- Loại trị liệu (UC12)
public class LoaiTriLieuDto
{
    public int MaLoai { get; init; }
    public string TenLoai { get; init; } = "";
    public int SoGoi { get; init; }
    public int SoPhong { get; init; }
}

public class LoaiTriLieuRequest
{
    public string? TenLoai { get; set; }
}

// ----- Gói liệu trình (UC12)
public class GoiLieuTrinhDto
{
    public int MaGoi { get; init; }
    public int MaLoai { get; init; }
    public string TenLoai { get; init; } = "";
    public string TenGoi { get; init; } = "";
    public int SoBuoi { get; init; }
    public int ThoiLuongBuoi { get; init; }
    public decimal Gia { get; init; }
    public string? MoTa { get; init; }
    public bool DangHoatDong { get; init; }
    public int LuotDangKy { get; init; }
}

public class GoiLieuTrinhRequest
{
    public int MaLoai { get; set; }
    public string? TenGoi { get; set; }
    public int SoBuoi { get; set; }
    public int ThoiLuongBuoi { get; set; }
    public decimal Gia { get; set; }
    public string? MoTa { get; set; }
}

public class DoiTrangThaiRequest
{
    public bool HoatDong { get; set; }
}

// ----- Nhân viên (UC13)
public class NhanVienDto
{
    public int MaNV { get; init; }
    public string HoTen { get; init; } = "";
    public string SoDienThoai { get; init; } = "";
    public string? Email { get; init; }
    public byte VaiTro { get; init; }
    public string? ChuyenMon { get; init; }
    public bool DangLamViec { get; init; }
    public string? TenDangNhap { get; init; }
}

public class NhanVienRequest
{
    public string? HoTen { get; set; }
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public byte VaiTro { get; set; }
    public string? ChuyenMon { get; set; }
    public string? TenDangNhap { get; set; }
    /// <summary>Bắt buộc khi thêm mới; khi sửa, để trống nếu không đặt lại mật khẩu.</summary>
    public string? MatKhau { get; set; }
}

public class KyThuatVienDto
{
    public int MaNV { get; init; }
    public string HoTen { get; init; } = "";
    public string? ChuyenMon { get; init; }
}

// ----- Phòng, giường (UC14)
public class PhongDto
{
    public int MaPhong { get; init; }
    public string TenPhong { get; init; } = "";
    public int MaLoai { get; init; }
    public string TenLoai { get; init; } = "";
    public List<GiuongDto> Giuong { get; init; } = [];
}

public class GiuongDto
{
    public int MaGiuong { get; init; }
    public int MaPhong { get; init; }
    public string TenGiuong { get; init; } = "";
    public int LichHomNay { get; set; }
    public int Lich7NgayToi { get; set; }
    /// <summary>Đã từng có lịch hẹn: không xóa được.</summary>
    public bool DaCoLich { get; set; }
}

public class PhongRequest
{
    public string? TenPhong { get; set; }
    public int MaLoai { get; set; }
}

public class GiuongRequest
{
    public int MaPhong { get; set; }
    public string? TenGiuong { get; set; }
}

public class ThongBaoDto
{
    public string Message { get; init; } = "";
    public bool CanhBao { get; init; }
}
