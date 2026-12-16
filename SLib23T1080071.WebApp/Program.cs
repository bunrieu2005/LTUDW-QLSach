using Microsoft.AspNetCore.Authentication.Cookies;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.DataLayer.SQLServer;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Add MVC services
builder.Services.AddControllersWithViews();

// 1. Authentication (Bổ sung các thuộc tính bảo mật Cookie giống trên bảng)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.Name = "SLib23T1080001.Auth";
        options.Cookie.HttpOnly = true;                                // Chống truy cập Cookie qua JavaScript (XSS)
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;       // Chỉ gửi Cookie qua HTTPS
        options.Cookie.SameSite = SameSiteMode.Lax;                    // Chống tấn công CSRF

        options.ExpireTimeSpan = TimeSpan.FromHours(8);                // Thời hạn đăng nhập 8 tiếng
        options.SlidingExpiration = true;
    });

// 2. ĐĂNG KÝ DỊCH VỤ AUTHORIZATION
builder.Services.AddAuthorization();

// 3. Cấu hình Culture mặc định Việt Nam (định dạng dd/MM/yyyy, số thập phân...)
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// Đăng ký DbHelper
builder.Services.AddScoped<DbHelper>();

// Đăng ký Repositories
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<ILanguageRepository, LanguageRepository>();
builder.Services.AddScoped<IPublisherRepository, PublisherRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ILocationRepository, LocationRepository>();
builder.Services.AddScoped<IMemberTypeRepository, MemberTypeRepository>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IBookRepository, BookRepository>();

// Đăng ký Services
builder.Services.AddScoped<AuthorService>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddScoped<PublisherService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<LocationService>();
builder.Services.AddScoped<MemberTypeService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<BookService>();

builder.Services.AddScoped<ILoanRepository, LoanRepository>();
builder.Services.AddScoped<LoanService>();

builder.Services.AddScoped<IReturnRepository, ReturnRepository>();
builder.Services.AddScoped<ReturnService>();

builder.Services.AddScoped<IBookCopyRepository, BookCopyRepository>();
builder.Services.AddScoped<BookCopyService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();

app.UseRouting();

// 3. KÍCH HOẠT MIDDLEWARE (Bắt buộc Authentication đứng trước Authorization)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Author}/{action=Index}/{id?}");

app.Run();