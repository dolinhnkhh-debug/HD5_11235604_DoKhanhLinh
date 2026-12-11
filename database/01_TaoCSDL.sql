/* ============================================================
   CSDL hệ thống quản lý đặt lịch hẹn - Phòng khám VLTL Remedy
   Phiên bản 2: 12 bảng (tách lễ tân/kỹ thuật viên, ca làm việc,
   loại trị liệu, phòng - giường). Tạo CSDL RemedyBooking_v2.
   Hệ quản trị: Microsoft SQL Server 2019 trở lên. Chạy lại được.
   ============================================================ */
IF DB_ID(N'RemedyBooking_v2') IS NULL CREATE DATABASE RemedyBooking_v2;
GO
USE RemedyBooking_v2;
GO

-- Cho phép chạy lại script: xóa bảng cũ theo thứ tự khóa ngoại
DROP TABLE IF EXISTS dbo.LichHen;
DROP TABLE IF EXISTS dbo.DangKyGoi;
DROP TABLE IF EXISTS dbo.CaLamViec;
DROP TABLE IF EXISTS dbo.TaiKhoan;
DROP TABLE IF EXISTS dbo.Giuong;
DROP TABLE IF EXISTS dbo.Phong;
DROP TABLE IF EXISTS dbo.GoiLieuTrinh;
DROP TABLE IF EXISTS dbo.LoaiTriLieu;
DROP TABLE IF EXISTS dbo.BenhNhan;
DROP TABLE IF EXISTS dbo.LeTan;
DROP TABLE IF EXISTS dbo.KyThuatVien;
DROP TABLE IF EXISTS dbo.NhanVien;
GO

-- Thông tin chung của nhân viên
CREATE TABLE dbo.NhanVien (
    MaNV             int IDENTITY(1,1)    NOT NULL,
    HoTen            nvarchar(100)        NOT NULL,
    SoDienThoai      varchar(15)          NOT NULL,
    Email            nvarchar(100)        NULL,
    VaiTro           tinyint              NOT NULL,
    DangLamViec      bit                  NOT NULL CONSTRAINT DF_NhanVien_DangLamViec DEFAULT (1),
    CONSTRAINT PK_NhanVien PRIMARY KEY (MaNV),
    CONSTRAINT UQ_NhanVien_SoDienThoai UNIQUE (SoDienThoai),
    CONSTRAINT CK_NhanVien_VaiTro CHECK (VaiTro IN (1, 2, 3))
);
GO

-- Lễ tân - người bán gói và đặt lịch (quản lý kiêm lễ tân cũng có dòng ở đây)
CREATE TABLE dbo.LeTan (
    MaNV             int                  NOT NULL,
    CONSTRAINT PK_LeTan PRIMARY KEY (MaNV),
    CONSTRAINT FK_LeTan_MaNV FOREIGN KEY (MaNV) REFERENCES dbo.NhanVien(MaNV)
);
GO

-- Kỹ thuật viên - người thực hiện buổi trị liệu
CREATE TABLE dbo.KyThuatVien (
    MaNV             int                  NOT NULL,
    ChuyenMon        nvarchar(200)        NULL,
    CONSTRAINT PK_KyThuatVien PRIMARY KEY (MaNV),
    CONSTRAINT FK_KyThuatVien_MaNV FOREIGN KEY (MaNV) REFERENCES dbo.NhanVien(MaNV)
);
GO

-- Tài khoản đăng nhập của nhân viên
CREATE TABLE dbo.TaiKhoan (
    MaTK             int IDENTITY(1,1)    NOT NULL,
    MaNV             int                  NOT NULL,
    TenDangNhap      varchar(50)          NOT NULL,
    MatKhauBam       varchar(255)         NOT NULL,
    DangHoatDong     bit                  NOT NULL CONSTRAINT DF_TaiKhoan_DangHoatDong DEFAULT (1),
    LanDangNhapCuoi  datetime2(0)         NULL,
    CONSTRAINT PK_TaiKhoan PRIMARY KEY (MaTK),
    CONSTRAINT FK_TaiKhoan_MaNV FOREIGN KEY (MaNV) REFERENCES dbo.NhanVien(MaNV),
    CONSTRAINT UQ_TaiKhoan_MaNV UNIQUE (MaNV),
    CONSTRAINT UQ_TaiKhoan_TenDangNhap UNIQUE (TenDangNhap)
);
GO

-- Ca làm việc của kỹ thuật viên do quản lý xếp
CREATE TABLE dbo.CaLamViec (
    MaCa             int IDENTITY(1,1)    NOT NULL,
    MaKTV            int                  NOT NULL,
    NgayLam          date                 NOT NULL,
    GioBatDau        time(0)              NOT NULL,
    GioKetThuc       time(0)              NOT NULL,
    CONSTRAINT PK_CaLamViec PRIMARY KEY (MaCa),
    CONSTRAINT FK_CaLamViec_MaKTV FOREIGN KEY (MaKTV) REFERENCES dbo.KyThuatVien(MaNV),
    CONSTRAINT CK_CaLamViec_Gio CHECK (GioKetThuc > GioBatDau)
);
GO

-- Loại trị liệu - quyết định phòng/thiết bị phù hợp
CREATE TABLE dbo.LoaiTriLieu (
    MaLoai           int IDENTITY(1,1)    NOT NULL,
    TenLoai          nvarchar(100)        NOT NULL,
    CONSTRAINT PK_LoaiTriLieu PRIMARY KEY (MaLoai),
    CONSTRAINT UQ_LoaiTriLieu_TenLoai UNIQUE (TenLoai)
);
GO

-- Danh mục gói liệu trình
CREATE TABLE dbo.GoiLieuTrinh (
    MaGoi            int IDENTITY(1,1)    NOT NULL,
    MaLoai           int                  NOT NULL,
    TenGoi           nvarchar(150)        NOT NULL,
    SoBuoi           int                  NOT NULL,
    ThoiLuongBuoi    int                  NOT NULL,
    Gia              decimal(12,0)        NOT NULL,
    MoTa             nvarchar(500)        NULL,
    DangHoatDong     bit                  NOT NULL CONSTRAINT DF_GoiLieuTrinh_DangHoatDong DEFAULT (1),
    CONSTRAINT PK_GoiLieuTrinh PRIMARY KEY (MaGoi),
    CONSTRAINT FK_GoiLieuTrinh_MaLoai FOREIGN KEY (MaLoai) REFERENCES dbo.LoaiTriLieu(MaLoai),
    CONSTRAINT UQ_GoiLieuTrinh_TenGoi UNIQUE (TenGoi),
    CONSTRAINT CK_GoiLieuTrinh_SoBuoi CHECK (SoBuoi > 0),
    CONSTRAINT CK_GoiLieuTrinh_ThoiLuongBuoi CHECK (ThoiLuongBuoi > 0),
    CONSTRAINT CK_GoiLieuTrinh_Gia CHECK (Gia >= 0)
);
GO

-- Phòng trị liệu, trang bị thiết bị cho một loại trị liệu
CREATE TABLE dbo.Phong (
    MaPhong          int IDENTITY(1,1)    NOT NULL,
    TenPhong         nvarchar(50)         NOT NULL,
    MaLoai           int                  NOT NULL,
    CONSTRAINT PK_Phong PRIMARY KEY (MaPhong),
    CONSTRAINT UQ_Phong_TenPhong UNIQUE (TenPhong),
    CONSTRAINT FK_Phong_MaLoai FOREIGN KEY (MaLoai) REFERENCES dbo.LoaiTriLieu(MaLoai)
);
GO

-- Giường trị liệu trong phòng - đơn vị được xếp lịch
CREATE TABLE dbo.Giuong (
    MaGiuong         int IDENTITY(1,1)    NOT NULL,
    MaPhong          int                  NOT NULL,
    TenGiuong        nvarchar(50)         NOT NULL,
    CONSTRAINT PK_Giuong PRIMARY KEY (MaGiuong),
    CONSTRAINT FK_Giuong_MaPhong FOREIGN KEY (MaPhong) REFERENCES dbo.Phong(MaPhong),
    CONSTRAINT UQ_Giuong_MaPhong_TenGiuong UNIQUE (MaPhong, TenGiuong)
);
GO

-- Hồ sơ bệnh nhân
CREATE TABLE dbo.BenhNhan (
    MaBN             int IDENTITY(1,1)    NOT NULL,
    HoTen            nvarchar(100)        NOT NULL,
    SoDienThoai      varchar(15)          NOT NULL,
    NgaySinh         date                 NULL,
    GioiTinh         nvarchar(10)         NULL,
    DiaChi           nvarchar(255)        NULL,
    GhiChu           nvarchar(500)        NULL,
    CONSTRAINT PK_BenhNhan PRIMARY KEY (MaBN),
    CONSTRAINT UQ_BenhNhan_SoDienThoai UNIQUE (SoDienThoai),
    CONSTRAINT CK_BenhNhan_GioiTinh CHECK (GioiTinh IN (N'Nam', N'Nữ', N'Khác'))
);
GO

-- Bệnh nhân đăng ký (mua) một gói liệu trình
CREATE TABLE dbo.DangKyGoi (
    MaDKG            int IDENTITY(1,1)    NOT NULL,
    MaBN             int                  NOT NULL,
    MaGoi            int                  NOT NULL,
    MaLeTan          int                  NOT NULL,
    NgayDangKy       date                 NOT NULL CONSTRAINT DF_DangKyGoi_NgayDangKy DEFAULT (CAST(GETDATE() AS date)),
    GiaDangKy        decimal(12,0)        NOT NULL,
    DaThanhToan      bit                  NOT NULL CONSTRAINT DF_DangKyGoi_DaThanhToan DEFAULT (0),
    SoBuoiConLai     int                  NOT NULL,
    TrangThai        tinyint              NOT NULL CONSTRAINT DF_DangKyGoi_TrangThai DEFAULT (1),
    CONSTRAINT PK_DangKyGoi PRIMARY KEY (MaDKG),
    CONSTRAINT FK_DangKyGoi_MaBN FOREIGN KEY (MaBN) REFERENCES dbo.BenhNhan(MaBN),
    CONSTRAINT FK_DangKyGoi_MaGoi FOREIGN KEY (MaGoi) REFERENCES dbo.GoiLieuTrinh(MaGoi),
    CONSTRAINT FK_DangKyGoi_MaLeTan FOREIGN KEY (MaLeTan) REFERENCES dbo.LeTan(MaNV),
    CONSTRAINT CK_DangKyGoi_GiaDangKy CHECK (GiaDangKy >= 0),
    CONSTRAINT CK_DangKyGoi_SoBuoiConLai CHECK (SoBuoiConLai >= 0),
    CONSTRAINT CK_DangKyGoi_TrangThai CHECK (TrangThai IN (1, 2))
);
GO

-- Lịch hẹn - một buổi trị liệu; đồng thời chiếm giờ trong ca của KTV và giờ sử dụng của giường
CREATE TABLE dbo.LichHen (
    MaLH             int IDENTITY(1,1)    NOT NULL,
    MaDKG            int                  NOT NULL,
    MaLeTan          int                  NOT NULL,
    MaKTV            int                  NOT NULL,
    MaGiuong         int                  NOT NULL,
    NgayHen          date                 NOT NULL,
    GioBatDau        time(0)              NOT NULL,
    GioKetThuc       time(0)              NOT NULL,
    TrangThai        tinyint              NOT NULL CONSTRAINT DF_LichHen_TrangThai DEFAULT (1),
    ThoiDiemCheckIn  datetime2(0)         NULL,
    GioKTThucTe      time(0)              NULL,
    MucDoDau         tinyint              NULL,
    KetQuaBuoi       nvarchar(1000)       NULL,
    SoLanDoiLich     int                  NOT NULL CONSTRAINT DF_LichHen_SoLanDoiLich DEFAULT (0),
    GhiChu           nvarchar(500)        NULL,
    NgayTao          datetime2(0)         NOT NULL CONSTRAINT DF_LichHen_NgayTao DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_LichHen PRIMARY KEY (MaLH),
    CONSTRAINT FK_LichHen_MaDKG FOREIGN KEY (MaDKG) REFERENCES dbo.DangKyGoi(MaDKG),
    CONSTRAINT FK_LichHen_MaLeTan FOREIGN KEY (MaLeTan) REFERENCES dbo.LeTan(MaNV),
    CONSTRAINT FK_LichHen_MaKTV FOREIGN KEY (MaKTV) REFERENCES dbo.KyThuatVien(MaNV),
    CONSTRAINT FK_LichHen_MaGiuong FOREIGN KEY (MaGiuong) REFERENCES dbo.Giuong(MaGiuong),
    CONSTRAINT CK_LichHen_TrangThai CHECK (TrangThai BETWEEN 1 AND 4),
    CONSTRAINT CK_LichHen_MucDoDau CHECK (MucDoDau BETWEEN 0 AND 10),
    CONSTRAINT CK_LichHen_SoLanDoiLich CHECK (SoLanDoiLich >= 0),
    CONSTRAINT CK_LichHen_Gio CHECK (GioKetThuc > GioBatDau)
);
GO

-- Chỉ mục phục vụ truy vấn nghiệp vụ
-- Kiểm tra trùng lịch theo kỹ thuật viên; xem lịch làm việc cá nhân
CREATE NONCLUSTERED INDEX IX_LichHen_KTV_Ngay ON dbo.LichHen (MaKTV, NgayHen) INCLUDE (GioBatDau, GioKetThuc, TrangThai);
-- Kiểm tra trùng lịch theo giường
CREATE NONCLUSTERED INDEX IX_LichHen_Giuong_Ngay ON dbo.LichHen (MaGiuong, NgayHen) INCLUDE (GioBatDau, GioKetThuc, TrangThai);
-- Lấy các buổi của một gói, đếm lịch chưa thực hiện
CREATE NONCLUSTERED INDEX IX_LichHen_DKG ON dbo.LichHen (MaDKG) INCLUDE (TrangThai);
-- Danh sách lịch trong ngày, lịch quá giờ chưa check-in
CREATE NONCLUSTERED INDEX IX_LichHen_Ngay_TrangThai ON dbo.LichHen (NgayHen, TrangThai) INCLUDE (GioBatDau);
-- Tìm ca bao trùm khung giờ khi đặt lịch, kiểm tra trùng ca
CREATE NONCLUSTERED INDEX IX_CaLamViec_KTV_Ngay ON dbo.CaLamViec (MaKTV, NgayLam) INCLUDE (GioBatDau, GioKetThuc);
-- Lấy gói đang sử dụng của bệnh nhân
CREATE NONCLUSTERED INDEX IX_DangKyGoi_BN ON dbo.DangKyGoi (MaBN, TrangThai);
GO

/* Truy vấn mẫu: kiểm tra trùng lịch khi đặt lịch (UC03) và đổi lịch (UC04)
   Hai khoảng [BĐ1, KT1) và [BĐ2, KT2) trùng nhau khi BĐ1 < KT2 AND BĐ2 < KT1.
   @MaLHBoQua = mã lịch đang đổi (UC04), NULL khi đặt lịch mới (UC03).
   Nên chạy trong giao dịch với khóa UPDLOCK, HOLDLOCK để hai lễ tân
   không cùng lúc đặt trùng một khung giờ. */
-- SELECT MaLH, MaKTV, MaGiuong, GioBatDau, GioKetThuc
-- FROM dbo.LichHen WITH (UPDLOCK, HOLDLOCK)
-- WHERE NgayHen = @NgayHen
--   AND (MaKTV = @MaKTV OR MaGiuong = @MaGiuong
--        OR MaDKG IN (SELECT MaDKG FROM dbo.DangKyGoi WHERE MaBN = @MaBN))
--   AND TrangThai <> 4                      -- bỏ qua lịch NoShow
--   AND (@MaLHBoQua IS NULL OR MaLH <> @MaLHBoQua)
--   AND GioBatDau < @GioKetThuc AND @GioBatDau < GioKetThuc;
-- Kèm điều kiện KTV có ca bao trùm khung giờ:
-- EXISTS (SELECT 1 FROM dbo.CaLamViec WHERE MaKTV = @MaKTV AND NgayLam = @NgayHen
--         AND GioBatDau <= @GioBatDau AND @GioKetThuc <= GioKetThuc)
