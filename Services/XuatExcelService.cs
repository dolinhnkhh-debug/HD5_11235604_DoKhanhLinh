using ClosedXML.Excel;
using Remedy.Api.Dtos;
using Remedy.Api.Infrastructure;

namespace Remedy.Api.Services;

/// <summary>
/// Xuất báo cáo ra tệp Excel (UC19) theo bốn mẫu BC01-BC04 đã thiết kế:
/// tình hình lịch hẹn theo tuần, doanh thu bán gói, năng suất KTV, danh sách không đến.
/// Các cột tổng, tỷ lệ, thành tiền được ghi bằng công thức để vẫn đúng khi người dùng sửa số.
/// </summary>
public class XuatExcelService(IWebHostEnvironment env)
{
    private const string TenFont = "Times New Roman";
    private static readonly XLColor NenTieuDe = XLColor.FromHtml("#E7E6E6");
    private static readonly XLColor NenTong = XLColor.FromHtml("#F2F2F2");

    public byte[] Xuat(BaoCaoTongHopDto bc, string nguoiLap)
    {
        using var wb = new XLWorkbook();
        var ky = $"Kỳ báo cáo: từ ngày {TienIch.Ngay(bc.TuNgay)} đến ngày {TienIch.Ngay(bc.DenNgay)}";
        BC01(wb.Worksheets.Add("BC01_LichHen"), bc, ky, nguoiLap);
        BC02(wb.Worksheets.Add("BC02_DoanhThuGoi"), bc, ky, nguoiLap);
        BC03(wb.Worksheets.Add("BC03_NangSuatKTV"), bc, ky, nguoiLap);
        BC04(wb.Worksheets.Add("BC04_KhongDen"), bc, ky, nguoiLap);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // ------------------------------------------------------------------ BC01
    private void BC01(IXLWorksheet ws, BaoCaoTongHopDto bc, string ky, string nguoiLap)
    {
        var r = TieuDe(ws, 8, "BC01", "BÁO CÁO TÌNH HÌNH LỊCH HẸN THEO TUẦN", ky, "Kỹ thuật viên: " + bc.TenKTV);
        DauBang(ws, r, ["STT", "Từ ngày", "Đến ngày", "Tổng lịch hẹn", "Hoàn thành", "Không đến", "Tỷ lệ không đến", "Lượt đổi lịch"]);
        var r0 = r + 1;
        for (var k = 0; k < bc.TheoTuan.Count; k++)
        {
            var t = bc.TheoTuan[k];
            var rr = r0 + k;
            So(ws.Cell(rr, 1), k + 1, null, true);
            Chu(ws.Cell(rr, 2), TienIch.Ngay(t.TuNgay), true);
            Chu(ws.Cell(rr, 3), TienIch.Ngay(t.DenNgay), true);
            CongThuc(ws.Cell(rr, 4), $"E{rr}+F{rr}", "#,##0");
            So(ws.Cell(rr, 5), t.HoanThanh, "#,##0");
            So(ws.Cell(rr, 6), t.KhongDen, "#,##0");
            CongThuc(ws.Cell(rr, 7), $"IFERROR(F{rr}/D{rr},0)", "0.0%");
            So(ws.Cell(rr, 8), t.LuotDoiLich, "#,##0");
        }
        var rt = r0 + bc.TheoTuan.Count;
        DongTong(ws, rt, 3, 8);
        foreach (var (c, cot) in new[] { (4, "D"), (5, "E"), (6, "F"), (8, "H") })
            CongThuc(ws.Cell(rt, c), $"SUM({cot}{r0}:{cot}{rt - 1})", "#,##0", true);
        CongThuc(ws.Cell(rt, 7), $"IFERROR(F{rt}/D{rt},0)", "0.0%", true);
        var cuoi = ChanTrang(ws, rt + 2, 8, nguoiLap,
        [
            "Ghi chú: Tổng lịch hẹn = Hoàn thành + Không đến. Lịch được đổi sang ngày khác chỉ tính một lần ở ngày diễn ra cuối cùng.",
            "Mỗi lượt không đến đã bị trừ 1 buổi của gói; lượt đổi lịch không trừ buổi."
        ]);
        TrangIn(ws, [6, 14, 14, 14, 13, 13, 15, 14], cuoi);
    }

    // ------------------------------------------------------------------ BC02
    private void BC02(IXLWorksheet ws, BaoCaoTongHopDto bc, string ky, string nguoiLap)
    {
        var r = TieuDe(ws, 8, "BC02", "BÁO CÁO DOANH THU BÁN GÓI LIỆU TRÌNH", ky, null);
        DauBang(ws, r, ["STT", "Mã gói", "Tên gói liệu trình", "Số buổi / gói", "Đơn giá (đ)", "Lượt đăng ký", "Thành tiền (đ)", "Tỷ trọng"]);
        var r0 = r + 1;
        var rt = r0 + bc.TheoGoi.Count;
        for (var k = 0; k < bc.TheoGoi.Count; k++)
        {
            var g = bc.TheoGoi[k];
            var rr = r0 + k;
            So(ws.Cell(rr, 1), k + 1, null, true);
            Chu(ws.Cell(rr, 2), $"G{g.MaGoi:00}", true);
            Chu(ws.Cell(rr, 3), g.TenGoi);
            So(ws.Cell(rr, 4), g.SoBuoi, "#,##0");
            So(ws.Cell(rr, 5), (double)g.DonGia, "#,##0");
            So(ws.Cell(rr, 6), g.LuotDangKy, "#,##0");
            CongThuc(ws.Cell(rr, 7), $"E{rr}*F{rr}", "#,##0");
            CongThuc(ws.Cell(rr, 8), $"IFERROR(G{rr}/$G${rt},0)", "0.0%");
        }
        DongTong(ws, rt, 5, 8);
        CongThuc(ws.Cell(rt, 6), $"SUM(F{r0}:F{rt - 1})", "#,##0", true);
        CongThuc(ws.Cell(rt, 7), $"SUM(G{r0}:G{rt - 1})", "#,##0", true);
        CongThuc(ws.Cell(rt, 8), $"SUM(H{r0}:H{rt - 1})", "0.0%", true);
        var cuoi = ChanTrang(ws, rt + 2, 8, nguoiLap,
        [
            "Ghi chú: Chỉ tính các lượt đăng ký gói đã thanh toán trong kỳ, sắp xếp theo thành tiền giảm dần.",
            "Đơn giá là giá tại thời điểm bán (GiaDangKy), một gói đổi giá trong kỳ được tách thành nhiều dòng; gói ngừng áp dụng vẫn được thống kê."
        ]);
        TrangIn(ws, [6, 10, 32, 13, 15, 13, 17, 11], cuoi);
    }

    // ------------------------------------------------------------------ BC03
    private void BC03(IXLWorksheet ws, BaoCaoTongHopDto bc, string ky, string nguoiLap)
    {
        var r = TieuDe(ws, 10, "BC03", "BÁO CÁO NĂNG SUẤT KỸ THUẬT VIÊN", $"{ky} ({bc.SoTuan} tuần)", null);
        // Ô J4 chứa số tuần trong kỳ, dùng để tính bình quân buổi/tuần (chữ trắng, không in ra)
        So(ws.Cell(4, 10), bc.SoTuan, null);
        ws.Cell(4, 10).Style.Font.FontColor = XLColor.White;
        ws.Cell(4, 10).Style.Border.OutsideBorder = XLBorderStyleValues.None;
        DauBang(ws, r, ["STT", "Mã NV", "Kỹ thuật viên", "Chuyên môn", "Buổi được phân công", "Hoàn thành",
            "Không đến", "Tỷ lệ không đến", "Giờ trị liệu", "Bình quân buổi / tuần"], 40);
        var r0 = r + 1;
        for (var k = 0; k < bc.TheoKTV.Count; k++)
        {
            var t = bc.TheoKTV[k];
            var rr = r0 + k;
            So(ws.Cell(rr, 1), k + 1, null, true);
            Chu(ws.Cell(rr, 2), $"NV{t.MaNV:00}", true);
            Chu(ws.Cell(rr, 3), t.HoTen);
            Chu(ws.Cell(rr, 4), t.ChuyenMon ?? "");
            CongThuc(ws.Cell(rr, 5), $"F{rr}+G{rr}", "#,##0");
            So(ws.Cell(rr, 6), t.HoanThanh, "#,##0");
            So(ws.Cell(rr, 7), t.KhongDen, "#,##0");
            CongThuc(ws.Cell(rr, 8), $"IFERROR(G{rr}/E{rr},0)", "0.0%");
            So(ws.Cell(rr, 9), t.GioTriLieu, "#,##0.0");
            CongThuc(ws.Cell(rr, 10), $"IFERROR(F{rr}/$J$4,0)", "#,##0.0");
        }
        var rt = r0 + bc.TheoKTV.Count;
        DongTong(ws, rt, 4, 10);
        foreach (var (c, cot, dd) in new[] { (5, "E", "#,##0"), (6, "F", "#,##0"), (7, "G", "#,##0"), (9, "I", "#,##0.0") })
            CongThuc(ws.Cell(rt, c), $"SUM({cot}{r0}:{cot}{rt - 1})", dd, true);
        CongThuc(ws.Cell(rt, 8), $"IFERROR(G{rt}/E{rt},0)", "0.0%", true);
        CongThuc(ws.Cell(rt, 10), $"IFERROR(F{rt}/$J$4,0)", "#,##0.0", true);
        var cuoi = ChanTrang(ws, rt + 2, 10, nguoiLap,
        [
            "Ghi chú: Buổi được phân công = Hoàn thành + Không đến. Giờ trị liệu tính theo thời gian thực tế của các buổi hoàn thành.",
            "Tỷ lệ không đến phản ánh mức độ vắng mặt của bệnh nhân trong lịch của từng kỹ thuật viên, không dùng để đánh giá lỗi của kỹ thuật viên."
        ]);
        TrangIn(ws, [6, 9, 22, 22, 13, 12, 11, 12, 12, 13], cuoi);
    }

    // ------------------------------------------------------------------ BC04
    private void BC04(IXLWorksheet ws, BaoCaoTongHopDto bc, string ky, string nguoiLap)
    {
        var r = TieuDe(ws, 10, "BC04", "DANH SÁCH BỆNH NHÂN KHÔNG ĐẾN (NO-SHOW)", ky, "Kỹ thuật viên: " + bc.TenKTV);
        DauBang(ws, r, ["STT", "Ngày hẹn", "Giờ hẹn", "Mã BN", "Bệnh nhân", "Số điện thoại", "Gói liệu trình",
            "Kỹ thuật viên", "Buổi còn lại sau khi trừ", "Lần không đến trong kỳ"], 40);
        var r0 = r + 1;
        for (var k = 0; k < bc.DanhSachKhongDen.Count; k++)
        {
            var n = bc.DanhSachKhongDen[k];
            var rr = r0 + k;
            So(ws.Cell(rr, 1), k + 1, null, true);
            Chu(ws.Cell(rr, 2), TienIch.Ngay(n.NgayHen), true);
            Chu(ws.Cell(rr, 3), TienIch.Gio(n.GioBatDau), true);
            Chu(ws.Cell(rr, 4), $"BN{n.MaBN:0000}", true);
            Chu(ws.Cell(rr, 5), n.TenBN);
            Chu(ws.Cell(rr, 6), n.SdtBN, true);
            Chu(ws.Cell(rr, 7), n.TenGoi);
            Chu(ws.Cell(rr, 8), n.TenKTV);
            So(ws.Cell(rr, 9), n.BuoiConLaiSauKhiTru, "#,##0", true);
            So(ws.Cell(rr, 10), n.LanKhongDenTrongKy, "#,##0", true);
        }
        var rl = r0 + Math.Max(bc.DanhSachKhongDen.Count, 1) - 1;
        if (bc.DanhSachKhongDen.Count == 0)
        {
            ws.Range(r0, 1, r0, 10).Merge();
            Chu(ws.Cell(r0, 1), "Không có lượt không đến trong kỳ báo cáo.", true);
            ws.Range(r0, 1, r0, 10).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
        var rs = rl + 2;
        var tongKet = new (string Nhan, string CongThuc)[]
        {
            ("Tổng số lượt không đến (đã trừ 1 buổi/lượt):", $"COUNTA(D{r0}:D{rl})"),
            ("Số bệnh nhân không đến:", $"IFERROR(SUMPRODUCT(1/COUNTIF(D{r0}:D{rl},D{r0}:D{rl})),0)"),
            ("Số bệnh nhân không đến từ 2 lần trở lên:", $"COUNTIF(J{r0}:J{rl},2)")
        };
        if (bc.DanhSachKhongDen.Count == 0)
            tongKet = [("Tổng số lượt không đến (đã trừ 1 buổi/lượt):", "0"), ("Số bệnh nhân không đến:", "0"),
                ("Số bệnh nhân không đến từ 2 lần trở lên:", "0")];
        for (var k = 0; k < tongKet.Length; k++)
        {
            ws.Range(rs + k, 1, rs + k, 5).Merge();
            var a = ws.Cell(rs + k, 1);
            a.Value = tongKet[k].Nhan;
            a.Style.Font.Bold = true;
            var b = ws.Cell(rs + k, 6);
            b.FormulaA1 = tongKet[k].CongThuc;
            b.Style.Font.Bold = true;
            b.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            b.Style.NumberFormat.Format = "#,##0";
        }
        var cuoi = ChanTrang(ws, rs + 4, 10, nguoiLap,
        [
            "Ghi chú: Chỉ liệt kê lịch hẹn ở trạng thái Không đến. Bệnh nhân báo hủy trước được đổi lịch nên không xuất hiện trong danh sách này.",
            "Lễ tân dùng danh sách để liên hệ nhắc lịch, đặc biệt với bệnh nhân không đến từ 2 lần trở lên."
        ]);
        TrangIn(ws, [6, 12, 9, 10, 18, 15, 25, 19, 13, 13], cuoi);
    }

    // ------------------------------------------------------------------ phần dùng chung của các mẫu
    private int TieuDe(IXLWorksheet ws, int soCot, string ma, string tieuDe, string ky, string? dongPhu)
    {
        ws.Style.Font.FontName = TenFont;
        ws.Style.Font.FontSize = 11;
        ws.ShowGridLines = false;

        var logo = Path.Combine(env.WebRootPath ?? "", "remedy_icon.png");
        if (File.Exists(logo))
            ws.AddPicture(logo).MoveTo(ws.Cell(1, 1)).WithSize(63, 62);

        var cotPhai = soCot - 1;
        string[] dong = ["PHÒNG KHÁM VẬT LÝ TRỊ LIỆU REMEDY",
            "Tầng 9, 154 Nguyễn Thái Học, Ba Đình, Hà Nội · Hotline: 1900 2115",
            "Hệ thống quản lý lịch hẹn Remedy"];
        for (var i = 0; i < 3; i++)
        {
            ws.Row(i + 1).Height = 18;
            ws.Range(i + 1, 3, i + 1, soCot - 2).Merge();
            var c = ws.Cell(i + 1, 3);
            c.Value = dong[i];
            c.Style.Font.FontSize = i == 0 ? 12 : 10;
            c.Style.Font.Bold = i == 0;
            c.Style.Font.Italic = i == 2;
            c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        string[] ben = [$"Mã báo cáo: {ma}", $"Ngày lập: {TienIch.Ngay(TienIch.HomNay())}"];
        for (var i = 0; i < 2; i++)
        {
            ws.Range(i + 1, cotPhai, i + 1, soCot).Merge();
            var c = ws.Cell(i + 1, cotPhai);
            c.Value = ben[i];
            c.Style.Font.FontSize = 10;
            c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }

        ws.Row(5).Height = 26;
        GopGiua(ws, 5, soCot, tieuDe).Style.Font.SetBold(true).Font.SetFontSize(15);
        GopGiua(ws, 6, soCot, ky).Style.Font.SetItalic(true);
        var row = 7;
        if (dongPhu != null)
        {
            GopGiua(ws, 7, soCot, dongPhu).Style.Font.SetItalic(true);
            row = 8;
        }
        return row + 1;
    }

    private static IXLCell GopGiua(IXLWorksheet ws, int r, int soCot, string text)
    {
        ws.Range(r, 1, r, soCot).Merge();
        var c = ws.Cell(r, 1);
        c.Value = text;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        return c;
    }

    private static void DauBang(IXLWorksheet ws, int r, string[] tieuDe, double cao = 34)
    {
        ws.Row(r).Height = cao;
        for (var j = 0; j < tieuDe.Length; j++)
        {
            var c = ws.Cell(r, j + 1);
            c.Value = tieuDe[j];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = NenTieuDe;
            c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            c.Style.Alignment.WrapText = true;
            c.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
    }

    private static void Khung(IXLCell c) => c.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

    private static void Chu(IXLCell c, string text, bool giua = false)
    {
        c.Value = text;
        Khung(c);
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
        if (giua) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        else c.Style.Alignment.Indent = 1;
    }

    private static void So(IXLCell c, double giaTri, string? dinhDang, bool giua = false)
    {
        c.Value = giaTri;
        Khung(c);
        if (dinhDang != null) c.Style.NumberFormat.Format = dinhDang;
        c.Style.Alignment.Horizontal = giua ? XLAlignmentHorizontalValues.Center : XLAlignmentHorizontalValues.Right;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    private static void CongThuc(IXLCell c, string congThuc, string dinhDang, bool dam = false)
    {
        c.FormulaA1 = congThuc;
        Khung(c);
        c.Style.NumberFormat.Format = dinhDang;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        c.Style.Font.Bold = dam;
        if (dam) c.Style.Fill.BackgroundColor = NenTong;
    }

    /// <summary>Dòng TỔNG CỘNG: gộp các cột nhãn, tô nền, kẻ khung cả dòng.</summary>
    private static void DongTong(IXLWorksheet ws, int r, int soCotNhan, int soCot)
    {
        ws.Range(r, 1, r, soCotNhan).Merge();
        var c = ws.Cell(r, 1);
        c.Value = "TỔNG CỘNG";
        c.Style.Font.Bold = true;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        var dong = ws.Range(r, 1, r, soCot);
        dong.Style.Fill.BackgroundColor = NenTong;
        dong.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        dong.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    /// <summary>Ghi chú, ngày lập và chữ ký; trả về dòng cuối cùng của vùng in.</summary>
    private static int ChanTrang(IXLWorksheet ws, int r, int soCot, string nguoiLap, string[] ghiChu)
    {
        foreach (var t in ghiChu)
        {
            ws.Range(r, 1, r, soCot).Merge();
            var c = ws.Cell(r, 1);
            c.Value = t;
            c.Style.Font.Italic = true;
            c.Style.Font.FontSize = 10;
            c.Style.Alignment.WrapText = true;
            ws.Row(r).Height = 28;
            r++;
        }
        r++;
        var giua = soCot / 2;
        var homNay = TienIch.HomNay();
        ws.Range(r, giua + 1, r, soCot).Merge();
        var ngay = ws.Cell(r, giua + 1);
        ngay.Value = $"Hà Nội, ngày {homNay.Day:00} tháng {homNay.Month:00} năm {homNay.Year}";
        ngay.Style.Font.Italic = true;
        ngay.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        r++;
        var khoi = new[] { (1, giua, "NGƯỜI LẬP BIỂU", nguoiLap), (giua + 1, soCot, "QUẢN LÝ PHÒNG KHÁM", "") };
        foreach (var (c0, c1, chucDanh, ten) in khoi)
        {
            ws.Range(r, c0, r, c1).Merge();
            var a = ws.Cell(r, c0);
            a.Value = chucDanh;
            a.Style.Font.Bold = true;
            a.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Range(r + 1, c0, r + 1, c1).Merge();
            var b = ws.Cell(r + 1, c0);
            b.Value = "(Ký, ghi rõ họ tên)";
            b.Style.Font.Italic = true;
            b.Style.Font.FontSize = 10;
            b.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Range(r + 5, c0, r + 5, c1).Merge();
            var n = ws.Cell(r + 5, c0);
            n.Value = ten;
            n.Style.Font.Bold = true;
            n.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
        return r + 6;
    }

    private static void TrangIn(IXLWorksheet ws, double[] doRong, int dongCuoi)
    {
        for (var j = 0; j < doRong.Length; j++) ws.Column(j + 1).Width = doRong[j];
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 1);
        ws.PageSetup.CenterHorizontally = true;
        ws.PageSetup.Margins.Left = 0.5;
        ws.PageSetup.Margins.Right = 0.5;
        ws.PageSetup.Margins.Top = 0.5;
        ws.PageSetup.Margins.Bottom = 0.5;
        ws.PageSetup.PrintAreas.Add(1, 1, dongCuoi, doRong.Length);
    }
}
