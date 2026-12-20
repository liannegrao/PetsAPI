
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi;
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
// CONEXÃO MYSQL
// =====================================

ConfiguracaoAmbiente.CompletarDesenvolvimento(builder);

var conexao = builder.Configuration
    .GetConnectionString("ConexaoBanco");

if (string.IsNullOrWhiteSpace(conexao))
{
    throw new InvalidOperationException(
        "ConnectionString não encontrada. " +
        "Defina ConnectionStrings__ConexaoBanco.");
}

if (conexao.IndexOf("CharSet=", StringComparison.OrdinalIgnoreCase) < 0 &&
    conexao.IndexOf("Character Set=", StringComparison.OrdinalIgnoreCase) < 0)
{
    conexao += ";CharSet=utf8mb4";
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        conexao,
        ServerVersion.AutoDetect(conexao)));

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

builder.Services.AddHttpContextAccessor();

builder.Services.AddHttpClient<AnimalService>(cliente =>
{
    cliente.Timeout = TimeSpan.FromSeconds(8);
});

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

FotoUrlPublica.Accessor = app.Services.GetRequiredService<IHttpContextAccessor>();
FotoUrlPublica.Ambiente = app.Environment;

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

// ARQUIVOS ESTÁTICOS - PLANO B

app.UseDefaultFiles();
app.UseStaticFiles();

// CONEXÃO COM ANGULAR

app.UseCors("Angular");

// =====================================
// ERROS 500 COM A POLÍTICA CORS ATUAL
// =====================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(erroApp =>
    {
        erroApp.Run(async context =>
        {
            await AplicarCorsDaPoliticaAtual(context);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode =
                    StatusCodes.Status500InternalServerError;
            }

            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                mensagem =
                    "Não foi possível concluir a operação."
            });
        });
    });
}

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

static async Task AplicarCorsDaPoliticaAtual(HttpContext context)
{
    var politica = await context.RequestServices
        .GetRequiredService<ICorsPolicyProvider>()
        .GetPolicyAsync(context, "Angular");

    if (politica == null)
    {
        return;
    }

    var resultado = context.RequestServices
        .GetRequiredService<ICorsService>()
        .EvaluatePolicy(context, politica);

    context.RequestServices
        .GetRequiredService<ICorsService>()
        .ApplyResult(resultado, context.Response);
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
// IDENTIFICAR CONFLITOS DO BANCO
// =====================================

static bool EhConflitoBanco(Exception ex)
{
    return ErrosBanco.EhConflitoConcorrencia(ex);
}

