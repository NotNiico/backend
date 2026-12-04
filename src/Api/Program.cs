using Microsoft.AspNetCore.HttpOverrides;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Dapper;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Api.Middleware;
using Application.Interfaces;
using Domain.Enums;
using Infrastructure.Auth;
using Infrastructure.Geo;
using Infrastructure.Payments;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Infrastructure.TypeHandlers;

SqlMapper.AddTypeHandler(new EnumStringTypeHandler<ReservationType>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<BookingMode>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<PaymentStatus>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<LedgerAccount>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<LedgerEntryKind>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<PayoutKind>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<SubscriptionStatus>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<SuspensionReason>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<SubscriptionEventKind>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<InvoiceKind>());
SqlMapper.AddTypeHandler(new EnumStringTypeHandler<InvoiceStatus>());
SqlMapper.AddTypeHandler(new UtcDateTimeTypeHandler());
SqlMapper.AddTypeHandler(typeof(DateTime?), new UtcDateTimeTypeHandler());
SqlMapper.AddTypeHandler(new TimeOnlyTypeHandler());

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException(
        "Falta la clave Jwt:Key. Configurala con 'dotnet user-secrets set \"Jwt:Key\" \"<clave>\"' " +
        "(desarrollo) o con la variable de entorno Jwt__Key (producción).");

builder.Services.AddSingleton(TimeProvider.System);

// Repositorios
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISpaceRepository, SpaceRepository>();
builder.Services.AddScoped<IResourceRepository, ResourceRepository>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<IApprovalRepository, ApprovalRepository>();
builder.Services.AddScoped<ICheckinRepository, CheckinRepository>();
builder.Services.AddScoped<ICoworkingRateRepository, CoworkingRateRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IUserTokenRepository, UserTokenRepository>();
builder.Services.AddScoped<IOrganizationRepository, OrganizationRepository>();
builder.Services.AddScoped<ISpaceImageRepository, SpaceImageRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<ILedgerRepository, LedgerRepository>();
builder.Services.AddScoped<IPayoutAccountRepository, PayoutAccountRepository>();
builder.Services.AddScoped<IPayoutRepository, PayoutRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IPlanRepository, PlanRepository>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<ISubscriptionInvoiceRepository, SubscriptionInvoiceRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();

// Servicios
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IExternalIdentityValidator, GoogleIdentityValidator>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPaymentGateway, SimulatedPaymentGateway>();
builder.Services.AddScoped<IReservationNotifier, ReservationNotifier>();
builder.Services.AddScoped<IPayoutNotifier, PayoutNotifier>();
builder.Services.AddScoped<IPayoutAccountService, PayoutAccountService>();
builder.Services.AddScoped<IPayoutService, PayoutService>();
builder.Services.AddScoped<ICoworkingBookingService, CoworkingBookingService>();
builder.Services.AddScoped<ISubscriptionNotifier, SubscriptionNotifier>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<ISubscriptionBillingService, SubscriptionBillingService>();
builder.Services.AddHttpClient<IGeocoder, NominatimGeocoder>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Geocoding:BaseUrl"] ?? "https://nominatim.openstreetmap.org/");
    client.Timeout = TimeSpan.FromSeconds(3);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        builder.Configuration["Geocoding:UserAgent"] ?? "Optimeet/1.0 (support@optimeet.com)");
});

builder.Services.AddHostedService<Api.BackgroundServices.SuperAdminBootstrapService>();
builder.Services.AddHostedService<Api.BackgroundServices.ReservationExpirationService>();
builder.Services.AddHostedService<Api.BackgroundServices.MonthlyPayoutService>();
builder.Services.AddHostedService<Api.BackgroundServices.SubscriptionLifecycleService>();
// Almacenamiento de imágenes en {contentRoot}/wwwroot/uploads
var webRootPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
builder.Services.AddSingleton<IFileStorage>(_ => new LocalFileStorage(webRootPath));

// JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(Api.Controllers.CoworkingController.PublicCatalogPolicy, ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.AddPolicy(Api.Controllers.AuthController.CredentialsPolicy, ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Hubo demasiados intentos seguidos. Podés volver a intentar en unos minutos." },
            cancellationToken);
    };
});

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.Converters.Add(new Api.Json.UtcDateTimeConverter());
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegá tu token JWT acá (sin la palabra Bearer)"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            Array.Empty<string>()
        }
    });
});


var frontendOrigins = new[]
    {
        builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:5173",
        builder.Configuration["Frontend:CoworkingBaseUrl"] ?? "http://localhost:5174",
    }
    .Select(url => url.TrimEnd('/'))
    .Distinct()
    .ToArray();

builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins(frontendOrigins)
     .AllowAnyHeader().AllowAnyMethod()));

var trustProxy = builder.Configuration.GetValue<bool>("Proxy:TrustForwardedHeaders");
if (trustProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (trustProxy)
    app.UseForwardedHeaders();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors("AllowFrontend");
app.UseRateLimiter();

var uploadsPath = Path.Combine(webRootPath, "uploads");
Directory.CreateDirectory(uploadsPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads",
    OnPrepareResponse = ctx =>
        ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable"
});

app.UseAuthentication();  // <-- ANTES de Authorization
app.UseAuthorization();
app.MapControllers();
app.Run();