using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Remedy.Api.Data;
using Remedy.Api.Infrastructure;
using Remedy.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- Tầng dữ liệu: EF Core + SQL Server
builder.Services.AddDbContext<RemedyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RemedyBooking")));

// ---- Tầng nghiệp vụ
builder.Services.AddScoped<DatLichService>();
builder.Services.AddScoped<BuoiTriLieuService>();
builder.Services.AddScoped<BaoCaoService>();
builder.Services.AddScoped<XuatExcelService>();

// ---- Web API: lỗi kiểm tra dữ liệu trả về { message } bằng tiếng Việt
builder.Services
    .AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = context =>
    {
        var truong = context.ModelState.Where(x => x.Value is { Errors.Count: > 0 }).Select(x => x.Key);
        return new BadRequestObjectResult(new { message = "Dữ liệu gửi lên không hợp lệ: " + string.Join(", ", truong) });
    });

// ---- Đăng nhập bằng cookie, phân quyền theo vai trò (LeTan, KyThuatVien, QuanLy)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "Remedy.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.ExpireTimeSpan = TimeSpan.FromHours(10);
        o.SlidingExpiration = true;
        // API trả mã 401/403 thay vì chuyển hướng sang trang đăng nhập
        o.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return ctx.Response.WriteAsJsonAsync(new { message = "Vui lòng đăng nhập." });
        };
        o.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return ctx.Response.WriteAsJsonAsync(new { message = "Tài khoản của bạn không có quyền dùng chức năng này." });
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<XuLyLoiMiddleware>();

// Giao diện React đã build nằm trong wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
