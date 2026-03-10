using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Samadhan.API.Data;
using Samadhan.API.Data.Repositories;
using Samadhan.API.Services;
using Samadhan.API.Middleware;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ───────── SWAGGER ─────────
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Samadhan API",
        Version = "v1"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// ───────── SQL SERVER ─────────
var connStr = builder.Configuration.GetConnectionString("Default")
              ?? "Server=localhost\\SQLEXPRESS;Database=PORTALDb;Trusted_Connection=True;TrustServerCertificate=True";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connStr, o => o.UseCompatibilityLevel(100)));
// ───────── JWT AUTHENTICATION ─────────
var jwtKey = builder.Configuration["Jwt:Key"]
             ?? "SamadhanSecretKey2024ABCDEFGHIJKLMNOP";

var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = "SamadhanAPI",
            ValidAudience = "SamadhanClient",

            IssuerSigningKey = new SymmetricSecurityKey(keyBytes)
        };
    });

builder.Services.AddAuthorization();

// ───────── CORS (Angular) ─────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular",
        policy =>
        {
            policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
        });
});

// ───────── REPOSITORY PATTERN ─────────
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<ICaseRepository, CaseRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IQueryRepository, QueryRepository>();

// ───────── SERVICES ─────────
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CaseService>();
builder.Services.AddScoped<QueryService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<AuditService>();

var app = builder.Build();

// ───────── DATABASE CREATE ─────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    try
    {
        db.Database.EnsureCreated();
        DbSeeder.Seed(db);

        Console.WriteLine("Database ready");
    }
    catch (Exception ex)
    {
        Console.WriteLine("DB Warning: " + ex.Message);
    }
}

// ───────── MIDDLEWARE ─────────
app.UseHttpsRedirection();

// Add Request/Response Logging Middleware
//app.UseMiddleware<RequestResponseLoggingMiddleware>();
app.UseCors("Angular");

// ───────── SWAGGER ─────────
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Samadhan API v1");
    c.RoutePrefix = "swagger";
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ───────── ROOT REDIRECT ─────────
app.MapGet("/", () => Results.Redirect("/swagger"))
   .ExcludeFromDescription();

app.Run();