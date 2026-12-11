using Microsoft.EntityFrameworkCore;
using Remedy.Api.Entities;

namespace Remedy.Api.Data;

/// <summary>
/// Ngữ cảnh Entity Framework Core, ánh xạ các lớp thực thể với 12 bảng cùng tên
/// trong CSDL RemedyBooking_v2 (tạo bằng script database/01_TaoCSDL.sql).
/// </summary>
public class RemedyDbContext(DbContextOptions<RemedyDbContext> options) : DbContext(options)
{
    public DbSet<NhanVien> NhanVien => Set<NhanVien>();
    public DbSet<LeTan> LeTan => Set<LeTan>();
    public DbSet<KyThuatVien> KyThuatVien => Set<KyThuatVien>();
    public DbSet<TaiKhoan> TaiKhoan => Set<TaiKhoan>();
    public DbSet<CaLamViec> CaLamViec => Set<CaLamViec>();
    public DbSet<LoaiTriLieu> LoaiTriLieu => Set<LoaiTriLieu>();
    public DbSet<GoiLieuTrinh> GoiLieuTrinh => Set<GoiLieuTrinh>();
    public DbSet<Phong> Phong => Set<Phong>();
    public DbSet<Giuong> Giuong => Set<Giuong>();
    public DbSet<BenhNhan> BenhNhan => Set<BenhNhan>();
    public DbSet<DangKyGoi> DangKyGoi => Set<DangKyGoi>();
    public DbSet<LichHen> LichHen => Set<LichHen>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<NhanVien>(e =>
        {
            e.ToTable("NhanVien");
            e.HasKey(x => x.MaNV);
            e.HasOne(x => x.TaiKhoan).WithOne(x => x.NhanVien).HasForeignKey<TaiKhoan>(x => x.MaNV);
            e.HasOne(x => x.LeTan).WithOne(x => x.NhanVien).HasForeignKey<LeTan>(x => x.MaNV);
            e.HasOne(x => x.KyThuatVien).WithOne(x => x.NhanVien).HasForeignKey<KyThuatVien>(x => x.MaNV);
        });

        mb.Entity<LeTan>(e =>
        {
            e.ToTable("LeTan");
            e.HasKey(x => x.MaNV);
            e.Property(x => x.MaNV).ValueGeneratedNever();
        });

        mb.Entity<KyThuatVien>(e =>
        {
            e.ToTable("KyThuatVien");
            e.HasKey(x => x.MaNV);
            e.Property(x => x.MaNV).ValueGeneratedNever();
        });

        mb.Entity<TaiKhoan>(e =>
        {
            e.ToTable("TaiKhoan");
            e.HasKey(x => x.MaTK);
        });

        mb.Entity<CaLamViec>(e =>
        {
            e.ToTable("CaLamViec");
            e.HasKey(x => x.MaCa);
            e.Property(x => x.GioBatDau).HasColumnType("time(0)");
            e.Property(x => x.GioKetThuc).HasColumnType("time(0)");
            e.HasOne(x => x.KyThuatVien).WithMany(x => x.CaLamViec).HasForeignKey(x => x.MaKTV);
        });

        mb.Entity<LoaiTriLieu>(e =>
        {
            e.ToTable("LoaiTriLieu");
            e.HasKey(x => x.MaLoai);
        });

        mb.Entity<GoiLieuTrinh>(e =>
        {
            e.ToTable("GoiLieuTrinh");
            e.HasKey(x => x.MaGoi);
            e.Property(x => x.Gia).HasColumnType("decimal(12,0)");
            e.HasOne(x => x.LoaiTriLieu).WithMany(x => x.GoiLieuTrinh).HasForeignKey(x => x.MaLoai);
        });

        mb.Entity<Phong>(e =>
        {
            e.ToTable("Phong");
            e.HasKey(x => x.MaPhong);
            e.HasOne(x => x.LoaiTriLieu).WithMany(x => x.Phong).HasForeignKey(x => x.MaLoai);
        });

        mb.Entity<Giuong>(e =>
        {
            e.ToTable("Giuong");
            e.HasKey(x => x.MaGiuong);
            e.HasOne(x => x.Phong).WithMany(x => x.Giuong).HasForeignKey(x => x.MaPhong);
        });

        mb.Entity<BenhNhan>(e =>
        {
            e.ToTable("BenhNhan");
            e.HasKey(x => x.MaBN);
        });

        mb.Entity<DangKyGoi>(e =>
        {
            e.ToTable("DangKyGoi");
            e.HasKey(x => x.MaDKG);
            e.Property(x => x.GiaDangKy).HasColumnType("decimal(12,0)");
            e.HasOne(x => x.BenhNhan).WithMany(x => x.DangKyGoi).HasForeignKey(x => x.MaBN);
            e.HasOne(x => x.GoiLieuTrinh).WithMany(x => x.DangKyGoi).HasForeignKey(x => x.MaGoi);
            e.HasOne(x => x.LeTan).WithMany().HasForeignKey(x => x.MaLeTan).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<LichHen>(e =>
        {
            e.ToTable("LichHen");
            e.HasKey(x => x.MaLH);
            e.Property(x => x.GioBatDau).HasColumnType("time(0)");
            e.Property(x => x.GioKetThuc).HasColumnType("time(0)");
            e.Property(x => x.GioKTThucTe).HasColumnType("time(0)");
            e.HasOne(x => x.DangKyGoi).WithMany(x => x.LichHen).HasForeignKey(x => x.MaDKG);
            e.HasOne(x => x.LeTan).WithMany().HasForeignKey(x => x.MaLeTan).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.KyThuatVien).WithMany().HasForeignKey(x => x.MaKTV).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Giuong).WithMany().HasForeignKey(x => x.MaGiuong).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
