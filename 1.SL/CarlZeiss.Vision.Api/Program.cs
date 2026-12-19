using System.Reflection;
using System.Text;
using CarlZeiss.Vision.BL.Common.Abstractions;
using CarlZeiss.Vision.BL.Common.Seeding;
using CarlZeiss.Vision.BL.Common.Services;
using CarlZeiss.Vision.BL.Validations.Validators;
using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Seeding;
using CarlZeiss.Vision.Api.Middleware;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();
builder.Host.UseSerilog();

builder.Services.Configure<SecuritySettings>(builder.Configuration.GetSection("SecuritySettings"));
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

#pragma warning disable CS0618
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Helpers.Impl.PasswordHasher>();
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Helpers.Interface.IPasswordHasher>(
    services => services.GetRequiredService<CarlZeiss.Vision.BL.Common.Helpers.Impl.PasswordHasher>());
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Services.Impl.JwtTokenService>();
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Services.Interface.IJwtTokenService>(
    services => services.GetRequiredService<CarlZeiss.Vision.BL.Common.Services.Impl.JwtTokenService>());
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Services.PasswordHasher>();
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Abstractions.IPasswordHasher>(
    services => services.GetRequiredService<CarlZeiss.Vision.BL.Common.Services.PasswordHasher>());
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Services.JwtTokenService>();
builder.Services.AddSingleton<CarlZeiss.Vision.BL.Common.Abstractions.IJwtTokenService>(
    services => services.GetRequiredService<CarlZeiss.Vision.BL.Common.Services.JwtTokenService>());
#pragma warning restore CS0618
builder.Services.AddScoped<DatabaseSeeder>(services => new DatabaseSeeder(
    services.GetRequiredService<CarlZeiss.Vision.DL.Repositories.Interface.IProductRepository>(),
    services.GetRequiredService<CarlZeiss.Vision.DL.Repositories.Interface.IProductTypeRepository>(),
    services.GetRequiredService<CarlZeiss.Vision.DL.Repositories.Interface.IUserRepository>(),
    services.GetRequiredService<CarlZeiss.Vision.BL.Common.Helpers.Interface.IPasswordHasher>(),
    services.GetRequiredService<CarlZeiss.Vision.DL.UnitOfWork.IUnitOfWork>(),
    services.GetRequiredService<ILogger<DatabaseSeeder>>()));
builder.Services.AddScoped<IDatabaseSeeder>(services => services.GetRequiredService<DatabaseSeeder>());
builder.Services.AddDataLayer(builder.Configuration);

builder.Services.AddValidatorsFromAssemblyContaining<CreateProductCommandValidator>();
builder.Services.AddScoped<CarlZeiss.Vision.BL.Common.Services.Interface.IProductService, ProductService>();
#pragma warning disable CS0618
builder.Services.AddScoped<CarlZeiss.Vision.BL.Common.Services.IProductService>(
    services => (CarlZeiss.Vision.BL.Common.Services.IProductService)
        services.GetRequiredService<CarlZeiss.Vision.BL.Common.Services.Interface.IProductService>());
#pragma warning restore CS0618
builder.Services.AddScoped<CarlZeiss.Vision.BL.Common.Services.Interface.IProductTypesService, ProductTypesService>();
#pragma warning disable CS0618
builder.Services.AddScoped<CarlZeiss.Vision.BL.Common.Services.IProductTypesService>(
    services => (CarlZeiss.Vision.BL.Common.Services.IProductTypesService)
        services.GetRequiredService<CarlZeiss.Vision.BL.Common.Services.Interface.IProductTypesService>());
#pragma warning restore CS0618
builder.Services.AddScoped<AuthService>(services => new AuthService(
    services.GetRequiredService<CarlZeiss.Vision.DL.Repositories.Interface.IUserRepository>(),
    services.GetRequiredService<CarlZeiss.Vision.BL.Common.Helpers.Interface.IPasswordHasher>(),
    services.GetRequiredService<CarlZeiss.Vision.BL.Common.Services.Interface.IJwtTokenService>(),
    services.GetRequiredService<IValidator<CarlZeiss.Vision.BL.Common.Models.LoginCommand>>(),
    services.GetRequiredService<ILogger<AuthService>>()));
builder.Services.AddScoped<CarlZeiss.Vision.BL.Common.Services.Interface.IAuthService>(
    services => services.GetRequiredService<AuthService>());
#pragma warning disable CS0618
builder.Services.AddScoped<CarlZeiss.Vision.BL.Common.Services.IAuthService>(
    services => services.GetRequiredService<AuthService>());
#pragma warning restore CS0618

builder.Services.AddControllers(options =>
{
    options.Filters.Add<RequestIdValidationFilter>();
    options.Filters.Add<ContractValidationFilter>();
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("assessment", new OpenApiInfo
    {
        Title = "Carl Zeiss Vision API",
        Version = "Assessment",
        Description = "REST API for managing products, stock, product types, and authentication for the Carl Zeiss Vision assessment."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "JWT Authorization header using the Bearer scheme. Example: Bearer {token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            }
        ] = Array.Empty<string>()
    });
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>() ?? new JwtSettings();
var securitySettings = builder.Configuration.GetSection("SecuritySettings").Get<SecuritySettings>() ?? new SecuritySettings();
if (string.IsNullOrWhiteSpace(jwtSettings.SigningKey))
{
    throw new InvalidOperationException("JwtSettings:SigningKey is not configured.");
}

if (!builder.Environment.IsDevelopment()
    && !builder.Environment.IsEnvironment("Testing")
    && (jwtSettings.SigningKey.StartsWith("local-dev-", StringComparison.Ordinal)
        || securitySettings.PasswordPepper.StartsWith("local-dev-", StringComparison.Ordinal)))
{
    throw new InvalidOperationException("Production secrets must be supplied through secure configuration.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
            ClockSkew = TimeSpan.FromMinutes(2)
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDev", policy => policy
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("CarlZeiss.Vision.Api"))
    .WithTracing(tracing => tracing.AddAspNetCoreInstrumentation().AddConsoleExporter())
    .WithMetrics(metrics => metrics.AddAspNetCoreInstrumentation().AddConsoleExporter());

var app = builder.Build();

try
{
    app.UseSerilogRequestLogging();
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseCors("AngularDev");
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/assessment/swagger.json", "Carl Zeiss Vision API");
        options.RoutePrefix = "swagger";
    });
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");
    app.MapGet("/", () => Results.Ok(new
    {
        name = "Carl Zeiss Vision API",
        health = "/health",
        swagger = "/swagger"
    })).AllowAnonymous();

    Log.Information("Starting Carl Zeiss Vision API.");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}