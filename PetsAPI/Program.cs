
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi;
using MySqlConnector;
using PetsAPI.Data;
using PetsAPI.Models;
using PetsAPI.Services;
using PetsAPI.Repositories;
using PetsAPI.Filters;

var builder = WebApplication.CreateBuilder(args);

// =====================================
// CONTROLLERS
// =====================================

builder.Services.AddControllers();

// =====================================
// SWAGGER COM AUTENTICAÇÃO JWT
// =====================================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PetsAPI - ThunderPets",
        Version = "v1",
        Description = "Sistema de adoção de animais."
    });

    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Informe somente o token JWT."
        });

    options.OperationFilter<JwtOperationFilter>();
});

// =====================================
// CONEXÃO COM O MYSQL
// =====================================

var conexao = builder.Configuration
    .GetConnectionString("ConexaoBanco");

if (string.IsNullOrWhiteSpace(conexao))
{
    throw new InvalidOperationException(
        "ConnectionString não encontrada.");
}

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

builder.Services.AddScoped<
    IAuthService, AuthService>();

builder.Services.AddScoped<
    IPetService, PetService>();

builder.Services.AddScoped<
    IAdocaoService, AdocaoService>();

builder.Services.AddScoped<
    IDepoimentoService, DepoimentoService>();

builder.Services.AddScoped<
    IMatchingService, MatchingService>();

// =====================================
// PROTEÇÃO DE SENHAS
// =====================================

builder.Services.AddScoped<
    IPasswordHasher<Usuario>,
    PasswordHasher<Usuario>>();

// =====================================
// CONFIGURAÇÃO JWT
// =====================================

var jwtChave = builder.Configuration["Jwt:Chave"];

if (string.IsNullOrWhiteSpace(jwtChave))
{
    throw new InvalidOperationException(
        "Chave JWT não configurada.");
}

var chaveBytes = Convert.FromBase64String(jwtChave);

if (chaveBytes.Length < 32)
{
    throw new InvalidOperationException(
        "A chave JWT deve ter pelo menos 32 bytes.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"];

if (string.IsNullOrWhiteSpace(jwtIssuer))
{
    throw new InvalidOperationException(
        "Issuer não configurado.");
}

var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException(
        "Audience não configurado.");
}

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

        // =====================================
        // VALIDAR USUÁRIO NO BANCO DE DADOS
        // =====================================

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var idToken = context.Principal?
                    .FindFirst("sub")?.Value;

                if (!int.TryParse(idToken, out int id) ||
                    id <= 0)
                {
                    context.Fail("Usuário inválido.");
                    return;
                }

                var repository = context.HttpContext
                    .RequestServices
                    .GetRequiredService<IUsuarioRepository>();

                var usuario =
                    await repository.ObterPorIdAsync(id);

                if (usuario == null || !usuario.Ativo)
                {
                    context.Fail("Usuário desativado.");
                    return;
                }

                var perfil =
                    usuario.Perfil.ToLowerInvariant();

                if (context.Principal?.IsInRole(perfil)
                    != true)
                {
                    context.Fail("Perfil não autorizado.");
                    return;
                }
            }
        };
    });

builder.Services.AddAuthorization();

// =====================================
// APIS EXTERNAS
// =====================================

builder.Services.AddHttpClient<AnimalService>();

builder.Services.AddHttpClient("imagens-externas", cliente =>
{
    cliente.Timeout = TimeSpan.FromSeconds(30);
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<
        IArmazenamentoImagem, ArmazenamentoImagemLocal>();
}
else if (string.Equals(
    builder.Configuration["Imagens:Provedor"],
    "Cloudinary",
    StringComparison.OrdinalIgnoreCase))
{
    if (!ImagensCloudinaryConfiguradas(builder.Configuration))
    {
        throw new InvalidOperationException(
            "Imagens:Provedor=Cloudinary exige CloudName, ApiKey e ApiSecret.");
    }

    builder.Services.AddSingleton<
        IArmazenamentoImagem, ArmazenamentoImagemCloudinary>();
}
else if (!string.IsNullOrWhiteSpace(
    builder.Configuration["Imagens:Provedor"]))
{
    throw new InvalidOperationException(
        "Imagens:Provedor deve ser Cloudinary ou ficar vazio.");
}
else
{
    builder.Services.AddSingleton<
        IArmazenamentoImagem, ArmazenamentoImagemLocal>();
}

// =====================================
// CORS - ANGULAR
// =====================================

var origensCors = LerOrigensCors(builder.Configuration);

if (builder.Environment.IsDevelopment() &&
    !origensCors.Contains(
        "http://localhost:4200",
        StringComparer.OrdinalIgnoreCase))
{
    origensCors.Add("http://localhost:4200");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular", policy =>
    {
        if (origensCors.Count == 0)
        {
            return;
        }

        policy.WithOrigins(origensCors.ToArray())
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

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "ThunderPets API v1");
    });
}

// =====================================
// MIDDLEWARES
// =====================================

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
else
{
    var cabecalhos = new ForwardedHeadersOptions
    {
        ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto
    };

    cabecalhos.KnownIPNetworks.Clear();
    cabecalhos.KnownProxies.Clear();
    app.UseForwardedHeaders(cabecalhos);
}

app.UseCors("Angular");

// =====================================
// TRATAMENTO DE CONFLITOS SIMULTÂNEOS
// =====================================

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex) when (
        !context.Response.HasStarted &&
        EhConflitoBanco(ex))
    {
        context.Response.StatusCode =
            StatusCodes.Status409Conflict;

        await context.Response.WriteAsJsonAsync(new
        {
            success = false,
            mensagem =
                "O registro foi alterado ou está em uso. " +
                "Atualize a página e tente novamente."
        });
    }
});

// =====================================
// AUTENTICAÇÃO E AUTORIZAÇÃO
// =====================================

app.UseAuthentication();

app.UseAuthorization();

// =====================================
// MAPEAR CONTROLLERS
// =====================================

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok"
}));

app.MapControllers();

app.Run();

static List<string> LerOrigensCors(IConfiguration configuration)
{
    var origens = new List<string>();
    var lista = configuration
        .GetSection("Cors:Origins")
        .Get<string[]>();

    if (lista != null)
    {
        origens.AddRange(lista);
    }

    var texto = configuration["Cors:Origins"];

    if (!string.IsNullOrWhiteSpace(texto))
    {
        origens.Add(texto);
    }

    return origens
        .SelectMany(origem => origem.Split(
            new[] { ',', ';' },
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries))
        .Where(origem => !string.IsNullOrWhiteSpace(origem))
        .Select(origem => origem.Trim())
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();
}

static bool ImagensCloudinaryConfiguradas(
    IConfiguration configuration)
{
    var provedor = configuration["Imagens:Provedor"];

    if (!string.Equals(
            provedor,
            "Cloudinary",
            StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    return !string.IsNullOrWhiteSpace(
            configuration["Imagens:Cloudinary:CloudName"]) &&
        !string.IsNullOrWhiteSpace(
            configuration["Imagens:Cloudinary:ApiKey"]) &&
        !string.IsNullOrWhiteSpace(
            configuration["Imagens:Cloudinary:ApiSecret"]);
}

// =====================================
// IDENTIFICAR CONFLITOS DO MYSQL
// =====================================

static bool EhConflitoBanco(Exception ex)
{
    for (Exception? erro = ex;
         erro != null;
         erro = erro.InnerException)
    {
        if (erro is DbUpdateConcurrencyException)
        {
            return true;
        }

        if (erro is MySqlException mysql &&
            (mysql.Number == 1213 ||
             mysql.Number == 1205))
        {
            return true;
        }
    }

    return false;
}
