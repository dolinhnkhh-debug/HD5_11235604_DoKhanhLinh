using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Services;

/// <summary>
/// Vòng đời một buổi trị liệu: Đã xác nhận → Đã check-in (UC05) → Hoàn thành (UC10),
/// hoặc Đã xác nhận → Không đến (UC06). Trừ buổi theo gói khi hoàn thành hoặc không đến.
///
/// Mỗi lịch hẹn chỉ bị trừ buổi đúng một lần mà không cần cột đánh dấu riêng: việc trừ buổi
/// đi kèm phép chuyển trạng thái có điều kiện (UPDATE ... WHERE TrangThai = trạng thái nguồn)
/// trong cùng một giao dịch. Nếu thao tác bị gửi lại hoặc hai người bấm cùng lúc, lần sau
/// không còn tìm thấy lịch ở trạng thái nguồn nên không trừ thêm.
/// </summary>
public class BuoiTriLieuService(RemedyDbContext db)
{
    private async Task<LichHen> LayLichHenAsync(int maLH) =>
        await db.LichHen.AsNoTracking().FirstOrDefaultAsync(l => l.MaLH == maLH)
        ?? throw new NghiepVuException("Không tìm thấy lịch hẹn.", StatusCodes.Status404NotFound);

    private static NghiepVuException DaThayDoi() =>
        new("Lịch hẹn vừa được cập nhật ở một thao tác khác. Vui lòng tải lại danh sách.", StatusCodes.Status409Conflict);

    /// <summary>Trừ một buổi của gói; khi số buổi còn lại về 0, gói chuyển sang Hoàn thành.</summary>
    private async Task TruBuoiAsync(int maDKG)
    {
        await db.DangKyGoi
            .Where(d => d.MaDKG == maDKG && d.SoBuoiConLai > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.SoBuoiConLai, d => d.SoBuoiConLai - 1));
        await db.DangKyGoi
            .Where(d => d.MaDKG == maDKG && d.SoBuoiConLai == 0 && d.TrangThai == TrangThaiGoi.DangSuDung)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThai, TrangThaiGoi.HoanThanh));
    }

    // ------------------------------------------------------------------ UC05 - check-in
    public async Task CheckInAsync(int maLH)
    {
        var lh = await LayLichHenAsync(maLH);
        if (lh.TrangThai != TrangThaiLichHen.Confirmed)
            throw new NghiepVuException("Chỉ check-in được lịch hẹn ở trạng thái Đã xác nhận.");
        if (lh.NgayHen != TienIch.HomNay())
            throw new NghiepVuException("Chỉ check-in được lịch hẹn của ngày hôm nay.");

        var bayGio = DateTime.Now;
        var n = await db.LichHen
            .Where(l => l.MaLH == maLH && l.TrangThai == TrangThaiLichHen.Confirmed)
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.TrangThai, TrangThaiLichHen.CheckedIn)
                .SetProperty(l => l.ThoiDiemCheckIn, (DateTime?)bayGio));
        if (n == 0) throw DaThayDoi();
    }

    // ------------------------------------------------------------------ UC06 - không đến
    public async Task GhiNhanKhongDenAsync(int maLH)
    {
        var lh = await LayLichHenAsync(maLH);
        if (lh.TrangThai != TrangThaiLichHen.Confirmed)
            throw new NghiepVuException("Chỉ ghi nhận không đến cho lịch hẹn chưa check-in.");
        var homNay = TienIch.HomNay();
        var daQuaGio = lh.NgayHen < homNay || (lh.NgayHen == homNay && TienIch.GioHienTai() > lh.GioBatDau);
        if (!daQuaGio)
            throw new NghiepVuException("Chưa đến giờ hẹn, chưa thể ghi nhận không đến. Nếu bệnh nhân báo bận, hãy dùng Đổi lịch.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var n = await db.LichHen
            .Where(l => l.MaLH == maLH && l.TrangThai == TrangThaiLichHen.Confirmed)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.TrangThai, TrangThaiLichHen.NoShow));
        if (n == 0) throw DaThayDoi();
        await TruBuoiAsync(lh.MaDKG);
        await tx.CommitAsync();
    }

    // ------------------------------------------------------------------ UC10 - hoàn thành buổi
    public async Task HoanThanhBuoiAsync(int maLH, int? mucDoDau, string? ketQua, int maKTV)
    {
        var lh = await LayLichHenAsync(maLH);
        if (lh.MaKTV != maKTV)
            throw new NghiepVuException("Buổi này không được phân công cho bạn.", StatusCodes.Status403Forbidden);
        if (lh.TrangThai != TrangThaiLichHen.CheckedIn)
            throw new NghiepVuException("Bệnh nhân chưa được lễ tân check-in nên chưa thể hoàn thành buổi.");
        if (mucDoDau is null or < 0 or > 10)
            throw new NghiepVuException("Vui lòng ghi mức độ đau bệnh nhân tự đánh giá theo thang 0-10.");
        var noiDung = TienIch.RongThanhNull(ketQua)
                      ?? throw new NghiepVuException("Vui lòng ghi kết quả buổi trị liệu trước khi hoàn thành.");
        if (noiDung.Length > 1000) noiDung = noiDung[..1000];

        var mucDo = (byte?)mucDoDau.Value;
        var gioKetThuc = (TimeOnly?)TienIch.GioHienTai();
        await using var tx = await db.Database.BeginTransactionAsync();
        var n = await db.LichHen
            .Where(l => l.MaLH == maLH && l.TrangThai == TrangThaiLichHen.CheckedIn)
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.TrangThai, TrangThaiLichHen.Completed)
                .SetProperty(l => l.MucDoDau, mucDo)
                .SetProperty(l => l.KetQuaBuoi, noiDung)
                .SetProperty(l => l.GioKTThucTe, gioKetThuc));
        if (n == 0) throw DaThayDoi();
        await TruBuoiAsync(lh.MaDKG);
        await tx.CommitAsync();
    }
}
