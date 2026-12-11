namespace Remedy.Api.Dtos;

// ----- Xếp ca làm việc cho kỹ thuật viên (UC11)
public class CaLamViecDto
{
    public int MaCa { get; init; }
    public int MaKTV { get; init; }
    public string TenKTV { get; init; } = "";
    public DateOnly NgayLam { get; init; }
    public TimeOnly GioBatDau { get; init; }
    public TimeOnly GioKetThuc { get; init; }
    /// <summary>Số lịch hẹn còn hiệu lực (Đã xác nhận, Đã check-in) nằm trong ca.</summary>
    public int SoLichHen { get; set; }
}

public class CaLamViecRequest
{
    public int MaKTV { get; set; }
    public DateOnly NgayLam { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
}

/// <summary>Sao chép toàn bộ ca của tuần trước sang tuần bắt đầu từ TuNgay (thứ Hai).</summary>
public class SaoChepTuanRequest
{
    public DateOnly TuNgay { get; set; }
}
