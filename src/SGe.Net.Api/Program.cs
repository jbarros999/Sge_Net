using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using SGe.Net.Api.Auth;
using SGe.Net.Api.Validation;
using SGe.Net.Application;
using SGe.Net.Application.Common;
using SGe.Net.Infrastructure;
using SGe.Net.Domain.Common;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Não use EventLog por padrão: em ambientes sem permissão de administrador ele
// lança uma exceção durante o próprio logging e mascara o erro original.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

const string JwtIssuer = "SGe.Net";

string jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key não configurada (dotnet user-secrets set \"Jwt:Key\" ...).");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = JwtIssuer,
        ValidateAudience = true,
        ValidAudience = JwtIssuer,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime = true,
    });
// Exige autenticação em tudo por padrão; [AllowAnonymous] libera o login.
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireClaim("idEmpresa")
        .Build());
builder.Services.AddScoped<TokenService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IEmpresaAtual, EmpresaAtual>();

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
// Mensagens de validação/binding amigáveis (PT) em TODOS os endpoints, no formato { erros: [...] }.
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = FriendlyValidation.Responder);
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// CORS para o dev server do Angular (<sge-lista>/<sge-ficha> em http://localhost:4200).
const string DevCorsPolicy = "SgeNetCors";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200"];
builder.Services.AddCors(options =>
    options.AddPolicy(DevCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
    options.AddPolicy("auth-password", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

// Application + Infrastructure (MySQL / repositórios). Connection string via User Secrets em dev.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var feature = context.Features.Get<IExceptionHandlerFeature>();
    var traceId = context.TraceIdentifier;
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>()
        .CreateLogger("SGe.Net.Api.GlobalExceptionHandler");
    if (feature?.Error is not null)
        logger.LogError(feature.Error, "Exceção não tratada em {Path} (TraceId={TraceId})",
            context.Request.Path, traceId);
    if (context.Response.HasStarted) return;
    var validation = feature?.Error as ValidacaoException;
    context.Response.StatusCode = validation is null
        ? StatusCodes.Status500InternalServerError
        : StatusCodes.Status400BadRequest;
    context.Response.ContentType = "application/json; charset=utf-8";
    await JsonSerializer.SerializeAsync(context.Response.Body, new
    {
        erros = validation?.Erros ?? ["Ocorreu um erro interno. Tente novamente."],
        traceId
    });
}));

// Configure the HTTP request pipeline.


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

}

app.UseHttpsRedirection();
app.UseCors(DevCorsPolicy);   // antes da autenticação: deixa o preflight (OPTIONS) passar sem 401
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
