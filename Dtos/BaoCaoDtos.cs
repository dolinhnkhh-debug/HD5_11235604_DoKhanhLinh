namespace Remedy.Api.Dtos;

/// <summary>Số liệu tổng hợp cho màn Báo cáo thống kê (UC18) và tệp Excel (UC19).</summary>
public class BaoCaoTongHopDto
{
    public DateOnly TuNgay { get; init; }
    public DateOnly DenNgay { get; init; }
    public int? MaKTV { get; init; }
    public string TenKTV { get; init; } = "Tất cả";
    public int SoTuan { get; init; }
    public int TongLichHen { get; init; }
    public int HoanThanh { get; init; }
    public int KhongDen { get; init; }
    public double TyLeKhongDen { get; init; }
    public int LuotDoiLich { get; init; }
    public decimal DoanhThu { get; init; }
    public int LuotDangKy { get; init; }
    public List<BaoCaoTuanDto> TheoTuan { get; init; } = [];
    public List<BaoCaoKtvDto> TheoKTV { get; init; } = [];
    public List<BaoCaoGoiDto> TheoGoi { get; init; } = [];
    public List<BaoCaoKhongDenDto> DanhSachKhongDen { get; init; } = [];
}

public class BaoCaoTuanDto
{
    public DateOnly TuNgay { get; init; }
    public DateOnly DenNgay { get; init; }
    public int HoanThanh { get; init; }
    public int KhongDen { get; init; }
    public int LuotDoiLich { get; init; }
}

public class BaoCaoKtvDto
{
    public int MaNV { get; init; }
    public string HoTen { get; init; } = "";
    public string? ChuyenMon { get; init; }
    public int HoanThanh { get; init; }
    public int KhongDen { get; init; }
    public double GioTriLieu { get; init; }
}

public class BaoCaoGoiDto
{
    public int MaGoi { get; init; }
    public string TenGoi { get; init; } = "";
    public int SoBuoi { get; init; }
    public decimal DonGia { get; init; }
    public int LuotDangKy { get; init; }
    public decimal DoanhThu { get; init; }
}

public class BaoCaoKhongDenDto
{
    public int MaLH { get; init; }
    public DateOnly NgayHen { get; init; }
    public TimeOnly GioBatDau { get; init; }
    public int MaBN { get; init; }
    public string TenBN { get; init; } = "";
    public string SdtBN { get; init; } = "";
    public string TenGoi { get; init; } = "";
    public string TenKTV { get; init; } = "";
    public int BuoiConLaiSauKhiTru { get; init; }
    public int LanKhongDenTrongKy { get; init; }
}
