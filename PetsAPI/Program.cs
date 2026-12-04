
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using PetsAPI.Data;
using PetsAPI.Models;
using PetsAPI.Services;
using PetsAPI.Repositories;

var builder = WebApplication.CreateBuilder(args);

// =====================================
// CONTROLLERS
// =====================================

builder.Services.AddControllers();

// =====================================
// SWAGGER
// =====================================

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// =====================================
// CONEXÃO COM O MYSQL
// =====================================

var conexao = builder.Configuration
    .GetConnectionString("ConexaoBanco")
    ?? throw new InvalidOperationException(
        "ConnectionString não encontrada.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        conexao,
        ServerVersion.AutoDetect(conexao)
    )
);

// =====================================
// REPOSITORIES
// =====================================

builder.Services.AddScoped<
    IUsuarioRepository, UsuarioRepository>();

builder.Services.AddScoped<
    IPetRepository, PetRepository>();

builder.Services.AddScoped<
    IAdocaoRepository, AdocaoRepository>();

builder.Services.AddScoped<
    IDepoimentoRepository, DepoimentoRepository>();


// =====================================
// SERVICES
// =====================================

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IPetService, PetService>();

builder.Services.AddScoped<IAdocaoService, AdocaoService>();

builder.Services.AddScoped<IDepoimentoService, DepoimentoService>();

builder.Services.AddScoped<IMatchingService, MatchingService>();

// =====================================
// PROTEÇÃO DE SENHAS
// =====================================

builder.Services.AddScoped<
    IPasswordHasher<Usuario>,
    PasswordHasher<Usuario>>();

// =====================================
// CONFIGURAÇÃO JWT
// =====================================

var jwtChave = builder.Configuration["Jwt:Chave"]
    ?? throw new InvalidOperationException(
        "Chave JWT não configurada.");

var chaveBytes = Convert.FromBase64String(jwtChave);

if (chaveBytes.Length < 32)
{
    throw new InvalidOperationException(
        "A chave JWT deve ter pelo menos 32 bytes.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "Issuer não configurado.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "Audience não configurado.");

builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(chaveBytes),

                ValidAlgorithms =
                    new[] { SecurityAlgorithms.HmacSha256 },

                NameClaimType = "sub",
                RoleClaimType = "role",

                ClockSkew = TimeSpan.Zero
            };
    });

builder.Services.AddAuthorization();

// =====================================
// APIS EXTERNAS
// =====================================

builder.Services.AddHttpClient<AnimalService>();

// =====================================
// CORS - ANGULAR
// =====================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// =====================================
// SWAGGER
// =====================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// =====================================
// MIDDLEWARES
// =====================================

app.UseHttpsRedirection();

app.UseCors("Angular");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
