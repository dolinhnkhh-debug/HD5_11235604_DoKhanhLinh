# Hệ thống quản lý đặt lịch hẹn - Phòng khám vật lý trị liệu Remedy

Mã nguồn kèm khóa luận *"Phát triển hệ thống quản lý đặt lịch hẹn tại Phòng khám vật lý trị liệu Remedy"* (Đỗ Khánh Linh, HTTTQL 65B).

Hệ thống chạy trên nền web, gồm ba lớp:

| Lớp | Công nghệ | Thư mục |
|---|---|---|
| Giao diện (Boundary) | React 19 (build sẵn vào `Remedy.Api/wwwroot`) | `remedy-web/` |
| Xử lý (Control) | ASP.NET Core Web API (.NET 8, C#), Entity Framework Core | `Remedy.Api/` |
| Dữ liệu (Entity) | Microsoft SQL Server (CSDL `RemedyBooking_v2`) | `database/` |

## 1. Cấu trúc thư mục

```
Remedy_v2/
├── database/
│   ├── 01_TaoCSDL.sql          Tạo CSDL RemedyBooking_v2: 12 bảng, ràng buộc, chỉ mục (chạy lại được)
│   └── 02_DuLieuMau.sql        Dữ liệu mẫu tính theo ngày chạy script (nhân viên, ca làm việc, gói, phòng,
│                               giường, bệnh nhân, đăng ký gói, lịch hẹn)
├── Remedy.Api/                 Backend + giao diện đã build
│   ├── Controllers/            AuthController, LichHenController, DangKyGoiController, BenhNhanController,
│   │                           CaLamViecController, GoiLieuTrinhController, LoaiTriLieuController,
│   │                           NhanVienController, PhongGiuongController, BaoCaoController
│   ├── Services/               DatLichService (tìm khung trống, đặt/đổi lịch), BuoiTriLieuService (check-in,
│   │                           không đến, hoàn thành, trừ buổi), BaoCaoService, XuatExcelService
│   ├── Entities/               NhanVien, LeTan, KyThuatVien, TaiKhoan, CaLamViec, LoaiTriLieu, GoiLieuTrinh,
│   │                           Phong, Giuong, BenhNhan, DangKyGoi, LichHen
│   ├── Data/RemedyDbContext.cs Ánh xạ EF Core với 12 bảng
│   ├── Dtos/                   Dữ liệu trao đổi JSON giữa giao diện và API
│   ├── Infrastructure/         Băm mật khẩu, xử lý lỗi, tiện ích
│   ├── wwwroot/                Giao diện React đã build (không cần Node.js để chạy)
│   └── appsettings.json        Chuỗi kết nối CSDL
├── remedy-web/                 Mã nguồn giao diện React (chỉ cần khi muốn sửa giao diện)
├── Remedy.sln                  Mở bằng Visual Studio
└── ChayDemo.bat                Chạy hệ thống bằng một cú nhấp đúp (Windows)
```

Phiên bản này dùng CSDL mới tên `RemedyBooking_v2`, nên chạy song song được với bản cũ `RemedyBooking` trên cùng máy.

## 2. Phần mềm cần cài trên máy

1. **.NET 8 SDK**: https://dotnet.microsoft.com/download/dotnet/8.0 (kiểm tra bằng lệnh `dotnet --list-sdks`). Dự án chọn .NET 8 vì chạy được trên Windows 10 chưa cập nhật đầy đủ; tệp `global.json` buộc dùng SDK 8.
2. **SQL Server 2022 Express** và **SQL Server Management Studio (SSMS)**. Khi cài Express, giữ tên instance mặc định `SQLEXPRESS`.
3. (Tùy chọn) **Node.js 22 LTS** - chỉ cần khi sửa mã nguồn giao diện trong `remedy-web`.
4. Lần chạy đầu tiên máy cần có Internet để .NET tải các gói NuGet (EF Core, ClosedXML). Các lần sau chạy được không cần mạng.

## 3. Cài đặt cơ sở dữ liệu

1. Mở SSMS, kết nối tới `.\SQLEXPRESS` (Authentication: Windows Authentication).
2. Mở và chạy (F5) `database/01_TaoCSDL.sql` - tạo CSDL `RemedyBooking_v2` và 12 bảng.
3. Mở và chạy `database/02_DuLieuMau.sql` - nạp dữ liệu mẫu. Kết quả cuối script cho biết số dòng của từng bảng.

Chuỗi kết nối hiện trỏ tới instance `SQLEXPRESS01`. Nếu máy dùng instance khác (ví dụ `SQLEXPRESS`, SQL Server Developer mặc định hoặc LocalDB), sửa trong `Remedy.Api/appsettings.json`:

```json
"RemedyBooking": "Server=.\\SQLEXPRESS01;Database=RemedyBooking_v2;Trusted_Connection=True;TrustServerCertificate=True"
```

- SQL Server bản thường (instance mặc định): `Server=localhost;...`
- LocalDB: `Server=(localdb)\\MSSQLLocalDB;...`

## 4. Chạy hệ thống

Cách 1 - nhấp đúp `ChayDemo.bat`.

Cách 2 - dòng lệnh:

```bash
cd Remedy.Api
dotnet run
```

Sau đó mở trình duyệt tại **http://localhost:5080**. Máy khác trong cùng mạng (điện thoại của kỹ thuật viên) truy cập được nếu chạy `dotnet run --urls http://0.0.0.0:5080` và mở cổng 5080 trên tường lửa.

### Tài khoản mẫu (mật khẩu chung: `Remedy@2026`)

| Tên đăng nhập | Họ tên | Vai trò | Màn hình đầu tiên |
|---|---|---|---|
| `quanly.hai` | Đỗ Thanh Hải | Quản lý | Lịch hôm nay (đủ menu Lễ tân + Quản lý) |
| `letan.ha` | Nguyễn Thu Hà | Lễ tân | Lịch hôm nay |
| `letan.maianh` | Vũ Mai Anh | Lễ tân | Lịch hôm nay |
| `ktv.bao` | Phạm Quốc Bảo | Kỹ thuật viên | Lịch của tôi |
| `ktv.chau` | Nguyễn Minh Châu | Kỹ thuật viên | Lịch của tôi |
| `ktv.dung` | Lê Hoàng Dũng | Kỹ thuật viên | Lịch của tôi |
| `ktv.giang` | Trần Thu Giang | Kỹ thuật viên | Lịch của tôi |
| `ktv.khoa` | Hoàng Văn Khoa | Kỹ thuật viên (đã nghỉ việc) | Không đăng nhập được |

## 5. Gợi ý kịch bản demo trước hội đồng

> **Chạy lại `02_DuLieuMau.sql` vào buổi sáng ngày bảo vệ.** Dữ liệu mẫu được tính theo ngày giờ chạy script: lịch đã qua giờ trong ngày được ghi là hoàn thành (kèm mức độ đau, kết quả buổi), lịch đang diễn ra là đã check-in, các lịch còn lại chờ đến. Hai lịch trong ngày (khoảng 9:30 và 14:00) được giữ ở trạng thái *Đã xác nhận* dù đã qua giờ, để demo chức năng ghi nhận bệnh nhân không đến.

1. **Đăng nhập** bằng `letan.ha`, thử nhập sai mật khẩu một lần để thấy thông báo "còn 4 lần thử".
2. **Lịch hôm nay**: lịch theo từng kỹ thuật viên kèm ca làm việc; vùng gạch chéo là ngoài ca, màu theo trạng thái, vạch giờ hiện tại.
3. **Đăng ký & mua gói** cho bệnh nhân mới: nhập số điện thoại chưa có, nhập hồ sơ, chọn gói, đánh dấu đã thanh toán, xác nhận (hồ sơ và gói được lưu cùng lúc). Thử nhập số `0912 345 678` cho bệnh nhân mới để thấy hệ thống phát hiện số đã có hồ sơ.
4. Bấm **Đặt lịch buổi đầu**: hệ thống hiện buổi cần đặt (ví dụ buổi 1/8) và các khung trống trong 7 ngày, mỗi khung gồm giờ và kỹ thuật viên đang trong ca; giường đúng loại trị liệu được gán tự động. Chọn khung, xác nhận.
5. **Tiếp đón & check-in**: check-in một bệnh nhân; với lịch đã quá giờ, bấm **Không đến** → hệ thống trừ 1 buổi.
6. **Đổi lịch**: chọn một lịch, chọn khung trống mới và lý do → số buổi còn lại giữ nguyên, số lần đổi lịch tăng 1, lịch sử đổi được lưu.
7. Đăng xuất, đăng nhập bằng kỹ thuật viên có bệnh nhân vừa check-in (ví dụ `ktv.chau`) → xem mức độ đau, kết quả buổi trước → chọn mức độ đau 0-10, ghi kết quả → **Hoàn thành buổi** → số buổi còn lại giảm 1.
8. Đăng nhập `quanly.hai`: **Xếp ca làm việc** (thêm ca, sao chép ca tuần trước; thử xóa ca còn lịch hẹn để thấy hệ thống chặn), **Gói liệu trình** (loại trị liệu, sửa giá: gói đã bán giữ giá lúc mua), **Nhân viên**, **Phòng / giường** (thêm giường vào phòng), **Báo cáo** → **Xuất Excel** (tệp gồm 4 mẫu BC01-BC04).

## 6. Sửa giao diện (tùy chọn)

```bash
cd remedy-web
npm install
npm run dev      # giao diện ở http://localhost:5173, gọi API của backend đang chạy ở cổng 5080
npm run build    # build lại vào Remedy.Api/wwwroot
```

## 7. Đối chiếu với phần phân tích, thiết kế trong khóa luận

| Ca sử dụng | API | Lớp xử lý |
|---|---|---|
| UC01 Đăng nhập | `POST /api/auth/dang-nhap` | `AuthController` |
| UC02 Đăng ký bệnh nhân và mua gói | `POST /api/dang-ky-goi` | `DangKyGoiController` |
| UC03 Đặt lịch hẹn | `GET /api/lich-hen/khung-trong`, `POST /api/lich-hen` | `DatLichService.TimKhungTrongAsync`, `DatLichAsync` |
| UC04 Đổi lịch hẹn | `GET /api/lich-hen/khung-trong?boQua=`, `PUT /api/lich-hen/{id}/doi-lich` | `DatLichService.DoiLichAsync` |
| UC05 Check-in | `POST /api/lich-hen/{id}/check-in` | `BuoiTriLieuService.CheckInAsync` |
| UC06 Ghi nhận không đến | `POST /api/lich-hen/{id}/khong-den` | `BuoiTriLieuService.GhiNhanKhongDenAsync` |
| UC07 Xem lịch hẹn trong ngày | `GET /api/lich-hen?ngay=` | `LichHenController` |
| UC08 Quản lý bệnh nhân | `GET/PUT /api/benh-nhan` | `BenhNhanController` |
| UC09 Xem lịch làm việc cá nhân | `GET /api/lich-hen/cua-toi`, `GET /api/ca-lam-viec/cua-toi` | `LichHenController`, `CaLamViecController` |
| UC10 Hoàn thành buổi trị liệu | `POST /api/lich-hen/{id}/hoan-thanh` | `BuoiTriLieuService.HoanThanhBuoiAsync` |
| UC11 Xếp ca làm việc | `/api/ca-lam-viec` | `CaLamViecController` |
| UC12 Quản lý gói liệu trình | `/api/goi-lieu-trinh`, `/api/loai-tri-lieu` | `GoiLieuTrinhController`, `LoaiTriLieuController` |
| UC13 Quản lý nhân viên | `/api/nhan-vien` | `NhanVienController` |
| UC14 Quản lý phòng, giường | `/api/phong-giuong` | `PhongGiuongController` |
| UC15 Xem báo cáo | `GET /api/bao-cao/tong-hop` | `BaoCaoService` |
| UC16 Xuất Excel | `GET /api/bao-cao/xuat-excel` | `XuatExcelService` (ClosedXML) |

Một số điểm cài đặt đáng chú ý:

- **Tìm khung trống**: trong 7 ngày, mỗi 30 phút tính từ đầu ca; một khung hợp lệ khi kỹ thuật viên có ca bao trùm khung, còn rảnh, bệnh nhân không có lịch khác và còn ít nhất một giường thuộc phòng cùng loại trị liệu với gói.
- **Chống trùng lịch**: điều kiện giao thoa `GioBatDau < giờ kết thúc mới AND giờ bắt đầu mới < GioKetThuc`, xét theo kỹ thuật viên, giường và chính bệnh nhân; bỏ qua lịch *Không đến*. Đặt lịch và đổi lịch kiểm tra lại trong giao dịch mức `Serializable`, nên hai lễ tân thao tác cùng lúc không thể đặt trùng một khung giờ; người đến sau nhận thông báo và danh sách khung được tải lại.
- **Trừ buổi đúng một lần**: không cần cột đánh dấu riêng. Việc trừ buổi đi kèm câu lệnh chuyển trạng thái có điều kiện (`UPDATE ... WHERE TrangThai = trạng thái nguồn`) trong cùng giao dịch; nếu thao tác bị gửi lại, lần sau không còn tìm thấy lịch ở trạng thái nguồn nên không trừ thêm. Khi số buổi còn lại về 0, gói chuyển sang *Hoàn thành*.
- **Giá lúc mua**: `DangKyGoi.GiaDangKy` lưu giá tại thời điểm bán; báo cáo doanh thu tính theo giá này.
- **Không xóa dữ liệu đã phát sinh**: gói, nhân viên chỉ chuyển trạng thái; giường chỉ xóa được khi chưa từng có lịch hẹn; ca chỉ xóa được khi không còn lịch hẹn chưa thực hiện.
- **Lịch sử đổi lịch**: mỗi lần đổi được ghi một dòng vào cột `GhiChu` của lịch hẹn theo dạng `[Đổi lịch|người đổi|ngày cũ|giờ cũ|ngày mới|giờ mới] lý do`.
- **Mật khẩu**: băm PBKDF2-SHA256, 100.000 vòng, muối ngẫu nhiên; khóa tạm 15 phút sau 5 lần nhập sai.

## 8. Xử lý sự cố thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `A network-related or instance-specific error…` khi mở trang | Kiểm tra dịch vụ *SQL Server (SQLEXPRESS)* đang chạy (Services.msc) và tên instance trong `appsettings.json`. |
| `Cannot open database "RemedyBooking_v2"` | Chưa chạy `01_TaoCSDL.sql`, hoặc chạy bằng tài khoản Windows khác. |
| `Failed to bind to address http://localhost:5080` | Cổng đang bị chiếm: chạy `dotnet run --urls http://localhost:5090`. |
| `NU1301 Unable to load the service index` khi chạy lần đầu | Máy chưa có Internet để tải gói NuGet. |
| Trang "Lịch hôm nay" trống | Dữ liệu mẫu được nạp vào ngày khác: chạy lại `02_DuLieuMau.sql`. |
