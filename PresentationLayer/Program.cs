using System;
using System.Reflection;
using BusinessLayer.Services;
using DataAccessLayer.Data;
using DataAccessLayer.Repository;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// DbContext (Postgres)
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// DI
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(1);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // hoạt động với cả HTTP và HTTPS
    o.Cookie.SameSite = SameSiteMode.Lax;           // Lax cho phép cookies hoạt động tốt hơn
});

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opts =>
    {
        opts.LoginPath = "/auth/login";
        opts.AccessDeniedPath = "/auth/denied";
        opts.ExpireTimeSpan = TimeSpan.FromHours(8);
        opts.SlidingExpiration = true;
        opts.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // hỗ trợ cả HTTP và HTTPS
        opts.Cookie.SameSite = SameSiteMode.Lax;
        opts.Cookie.HttpOnly = true;
        // opts.Cookie.Name = ".Web.Auth"; // (tuỳ chọn) đặt tên cookie
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers();

// --- SWAGGER ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PhuongCute API",
        Version = "v1",
        Description = "Test API với Cookie Auth + Session"
    });

    // (Tuỳ chọn) hiển thị XML comments (nếu bạn bật trong .csproj)
    // var xml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    // var xmlPath = Path.Combine(AppContext.BaseDirectory, xml);
    // options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

    // Khai báo "cookie auth" cho Swagger (OpenAPI 3 cho phép auth qua cookie)
    options.AddSecurityDefinition("cookieAuth", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Cookie,
        Name = ".AspNetCore.Cookies", // tên cookie mặc định; đổi nếu bạn đặt tên khác
        Description = "Cookie-based auth. Gọi /auth/login trước, trình duyệt sẽ lưu cookie và các request sau sẽ tự kèm theo."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "cookieAuth"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PhuongCute API v1");
        c.RoutePrefix = "swagger"; // truy cập: https://localhost:xxxx/swagger
    });
}

app.UseHttpsRedirection();

app.UseSession();          // ✅ phải trước Auth
app.UseAuthentication();   // ✅ để đọc cookie auth
app.UseAuthorization();

app.MapControllers();

app.Run();
