using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using VnPayMvc.Web.Config;
using VnPayMvc.Web.Data;
using VnPayMvc.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Database: SQL Server LocalDB
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options
        .UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
        // Migration viết tay: bỏ cảnh báo "pending model changes" để Migrate() không bị chặn.
        .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

// VNPAY
builder.Services.Configure<VnPayConfig>(builder.Configuration.GetSection("VnPay"));
builder.Services.AddScoped<IVnPayService, VnPayService>();
builder.Services.AddScoped<IPaymentProcessor, PaymentProcessor>();

builder.Services.AddControllersWithViews();

// Đọc X-Forwarded-Proto / X-Forwarded-For khi chạy sau Cloudflare Tunnel / ngrok.
// Thiếu cấu hình này, IPN (HTTPS bên ngoài, HTTP vào localhost) sẽ bị UseHttpsRedirection chuyển hướng và thất bại.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

var app = builder.Build();

// Tự động migrate + seed sản phẩm mẫu
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        DbInitializer.Initialize(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Không khởi tạo được database. Kiểm tra SQL Server LocalDB (sqllocaldb info) và ConnectionStrings:DefaultConnection.");
        throw;
    }

    var vnPay = scope.ServiceProvider.GetRequiredService<IOptions<VnPayConfig>>().Value;
    if (!vnPay.IsConfigured)
    {
        logger.LogWarning("Chưa cấu hình VnPay:TmnCode / VnPay:HashSecret. Website vẫn chạy nhưng nút thanh toán sẽ báo lỗi cấu hình.");
    }
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Kiểm tra nhanh cấu hình VNPAY đã nạp chưa (chỉ Development, không lộ giá trị bí mật).
if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/test-config", (IOptions<VnPayConfig> o) => new
    {
        TmnCode_Loaded = !string.IsNullOrEmpty(o.Value.TmnCode),
        HashSecret_Loaded = !string.IsNullOrEmpty(o.Value.HashSecret),
        SandboxReady = o.Value.IsConfigured,
        o.Value.BaseUrl,
        o.Value.ReturnUrl
    });
}

app.Run();
