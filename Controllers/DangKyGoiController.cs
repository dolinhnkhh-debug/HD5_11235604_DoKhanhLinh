using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Dtos;
using Remedy.Api.Entities;
using Remedy.Api.Infrastructure;
using Remedy.Api.Services;

namespace Remedy.Api.Controllers;

/// <summary>
/// Đăng ký bệnh nhân và mua gói (UC02). Với bệnh nhân mới, hồ sơ chỉ được lưu khi lễ tân
/// xác nhận mua gói, cùng một giao dịch với bản ghi đăng ký gói.
/// </summary>
[ApiController]
[Route("api/dang-ky-goi")]
[Authorize(Roles = Quyen.LeTanHoacQuanLy)]
public class DangKyGoiController(RemedyDbContext db) : ControllerBase
{
    /// <summary>Các gói bệnh nhân đã đăng ký (mặc định chỉ lấy gói đang sử dụng).</summary>
    [HttpGet]
    public Task<List<DangKyGoiDto>> DanhSach(int maBN, bool tatCa = false) =>
        db.DangKyGoi
            .Where(d => d.MaBN == maBN && (tatCa || d.TrangThai == TrangThaiGoi.DangSuDung))
            .OrderByDescending(d => d.NgayDangKy)
            .ChieuDto()
            .ToListAsync();

    [HttpPost]
    public async Task<ActionResult<DangKyGoiKetQuaDto>> DangKy(DangKyGoiRequest rq)
    {
        var maLeTan = User.MaNV();
        if (!await db.LeTan.AnyAsync(l => l.MaNV == maLeTan))
            throw new NghiepVuException("Tài khoản của bạn chưa được khai báo là lễ tân nên không thể bán gói.",
                StatusCodes.Status403Forbidden);
        var goi = await db.GoiLieuTrinh.FirstOrDefaultAsync(g => g.MaGoi == rq.MaGoi)
                  ?? throw new NghiepVuException("Vui lòng chọn gói liệu trình.");
        if (!goi.DangHoatDong)
            throw new NghiepVuException($"Gói {goi.TenGoi} đã ngừng áp dụng.");
        if (!rq.DaThanhToan)
            throw new NghiepVuException("Phòng khám thu tiền theo gói: cần xác nhận bệnh nhân đã thanh toán trước khi đăng ký.");

        await using var tx = await db.Database.BeginTransactionAsync();

        BenhNhan bn;
        var laBenhNhanMoi = rq.MaBN == null;
        if (!laBenhNhanMoi)
        {
            bn = await db.BenhNhan.FirstOrDefaultAsync(b => b.MaBN == rq.MaBN)
                 ?? throw new NghiepVuException("Không tìm thấy bệnh nhân.", StatusCodes.Status404NotFound);
        }
        else
        {
            // Bệnh nhân mới: lúc này mới lưu hồ sơ
            var thongTin = rq.BenhNhanMoi ?? throw new NghiepVuException("Vui lòng nhập thông tin bệnh nhân mới.");
            var (hoTen, sdt) = BenhNhanController.KiemTra(thongTin);
            var trung = await db.BenhNhan.FirstOrDefaultAsync(b => b.SoDienThoai == sdt);
            if (trung != null)
                throw new NghiepVuException(
                    $"Số điện thoại đã có trong hệ thống (BN{trung.MaBN:0000} - {trung.HoTen}). Hãy chọn hồ sơ cũ thay vì tạo mới.",
                    StatusCodes.Status409Conflict, new { trung.MaBN });
            bn = new BenhNhan
            {
                HoTen = hoTen,
                SoDienThoai = sdt,
                NgaySinh = thongTin.NgaySinh,
                GioiTinh = TienIch.RongThanhNull(thongTin.GioiTinh),
                DiaChi = TienIch.RongThanhNull(thongTin.DiaChi),
                GhiChu = TienIch.RongThanhNull(thongTin.GhiChu)
            };
            db.BenhNhan.Add(bn);
            await db.SaveChangesAsync();
        }

        var dkg = new DangKyGoi
        {
            MaBN = bn.MaBN,
            MaGoi = goi.MaGoi,
            MaLeTan = maLeTan,
            NgayDangKy = TienIch.HomNay(),
            GiaDangKy = goi.Gia,
            SoBuoiConLai = goi.SoBuoi,
            DaThanhToan = true,
            TrangThai = TrangThaiGoi.DangSuDung
        };
        db.DangKyGoi.Add(dkg);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new DangKyGoiKetQuaDto
        {
            MaBN = bn.MaBN,
            HoTen = bn.HoTen,
            BenhNhanMoi = laBenhNhanMoi,
            DangKy = await db.DangKyGoi.Where(d => d.MaDKG == dkg.MaDKG).ChieuDto().FirstAsync()
        };
    }
}
