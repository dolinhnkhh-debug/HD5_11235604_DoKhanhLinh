namespace Remedy.Api.Dtos;

public class DangNhapRequest
{
    public string? TenDangNhap { get; set; }
    public string? MatKhau { get; set; }
    /// <summary>Ghi nhớ đăng nhập: giữ cookie sau khi đóng trình duyệt.</summary>
    public bool GhiNho { get; set; }
}

public class NguoiDungDto
{
    public int MaNV { get; init; }
    public string HoTen { get; init; } = "";
    public byte VaiTro { get; init; }
    public string TenVaiTro { get; init; } = "";
    public string TenDangNhap { get; init; } = "";
    public string? ChuyenMon { get; init; }
}
