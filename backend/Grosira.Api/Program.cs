using System.Text;
using System.Text.Json.Serialization;
using Grosira.Api.Auth;
using Grosira.Api.Data;
using Grosira.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<GrosiraDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Grosira")));

builder.Services.AddScoped<LayananStok>();
builder.Services.AddScoped<LayananHarga>();
builder.Services.AddScoped<LayananPenomoran>();
builder.Services.AddScoped<LayananPenjualan>();
builder.Services.AddScoped<LayananShift>();
builder.Services.AddScoped<LayananRetur>();
builder.Services.AddScoped<LayananPembelian>();
builder.Services.AddScoped<LayananPengiriman>();
builder.Services.AddSingleton<LayananToken>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var kunci = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(kunci)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
              ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Semua kesalahan dikembalikan dalam bentuk yang sama agar frontend mudah menampilkannya.
app.UseExceptionHandler(cabang => cabang.Run(async ctx =>
{
    var fitur = ctx.Features.Get<IExceptionHandlerFeature>();
    var ex = fitur?.Error;
    ctx.Response.StatusCode = ex is InvalidOperationException or ArgumentException ? 400 : 500;
    ctx.Response.ContentType = "application/json";

    var pesan = ctx.Response.StatusCode == 400
        ? ex!.Message
        : "Terjadi kesalahan pada server. Coba ulangi, dan hubungi dukungan jika berlanjut.";

    app.Logger.LogError(ex, "Permintaan gagal: {Path}", ctx.Request.Path);
    await ctx.Response.WriteAsJsonAsync(new { pesan });
}));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/sehat", () => Results.Ok(new { status = "siap", waktu = DateTimeOffset.UtcNow }));

// Membuat pengguna demo bila basis data masih kosong.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GrosiraDbContext>();
    await Seeder.PastikanPenggunaDemoAsync(db, app.Logger);
}

app.Run();
