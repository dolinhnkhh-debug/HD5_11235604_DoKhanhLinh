namespace Remedy.Api.Dtos;

public class LichHenDto
{
    public int MaLH { get; init; }
    public int MaDKG { get; init; }
    public int MaBN { get; init; }
    public string TenBN { get; init; } = "";
    public string SdtBN { get; init; } = "";
    public string? GioiTinhBN { get; init; }
    public DateOnly? NgaySinhBN { get; init; }
    public int MaGoi { get; init; }
    public string TenGoi { get; init; } = "";
    public int ThoiLuongBuoi { get; init; }
    public int TongSoBuoi { get; init; }
    public int SoBuoiConLai { get; init; }
    /// <summary>Thứ tự của buổi trong gói (buổi 6/10).</summary>
    public int BuoiSo { get; init; }
    public int MaKTV { get; init; }
    public string TenKTV { get; init; } = "";
    public int MaGiuong { get; init; }
    public string TenGiuong { get; init; } = "";
    public string TenPhong { get; init; } = "";
    public string TenLeTan { get; init; } = "";
    public DateOnly NgayHen { get; init; }
    public TimeOnly GioBatDau { get; init; }
    public TimeOnly GioKetThuc { get; init; }
    public byte TrangThai { get; init; }
    public DateTime? ThoiDiemCheckIn { get; init; }
    public TimeOnly? GioKTThucTe { get; init; }
    public byte? MucDoDau { get; init; }
    public string? KetQuaBuoi { get; init; }
    public int SoLanDoiLich { get; init; }
    public string? GhiChu { get; init; }
}

/// <summary>Một khung trống: kỹ thuật viên đang trong ca và một giường đúng loại trị liệu cùng rảnh.</summary>
public class KhungTrongDto
{
    public DateOnly NgayHen { get; init; }
    public TimeOnly GioBatDau { get; init; }
    public TimeOnly GioKetThuc { get; init; }
    public int MaKTV { get; init; }
    public string TenKTV { get; init; } = "";
    public int MaGiuong { get; init; }
    public string TenGiuong { get; init; } = "";
    public string TenPhong { get; init; } = "";
}

public class DatLichRequest
{
    public int MaDKG { get; set; }
    public int MaKTV { get; set; }
    public int MaGiuong { get; set; }
    public DateOnly NgayHen { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public string? GhiChu { get; set; }
}

public class DoiLichRequest
{
    public int MaKTV { get; set; }
    public int MaGiuong { get; set; }
    public DateOnly NgayHen { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public string? LyDo { get; set; }
}

public class HoanThanhRequest
{
    public int? MucDoDau { get; set; }
    public string? KetQuaBuoi { get; set; }
}

/// <summary>Một lịch hẹn giao thoa với khung giờ đang chọn.</summary>
public class LichTrungDto
{
    public int MaLH { get; init; }
    public string TenBN { get; init; } = "";
    public string TenKTV { get; init; } = "";
    public string TenGiuong { get; init; } = "";
    public TimeOnly GioBatDau { get; init; }
    public TimeOnly GioKetThuc { get; init; }
    public bool TrungKTV { get; set; }
    public bool TrungGiuong { get; set; }
    public bool TrungBenhNhan { get; set; }
}

public class BuoiTruocDto
{
    public DateOnly NgayHen { get; init; }
    public int BuoiSo { get; init; }
    public string TenKTV { get; init; } = "";
    public byte? MucDoDau { get; init; }
    public string? KetQuaBuoi { get; init; }
}
