using MyHotels.Api.Autenticacao;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MyHotels.Infrastructure;
using MyHotels.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "MyHotels API", Version = "v1" });

    // Comentários /// dos controladores aparecem no Swagger.
    var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    if (File.Exists(xml))
    {
        options.IncludeXmlComments(xml);
    }

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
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

builder.Services.AddMyHotelsData(builder.Configuration);
builder.Services.AddMyHotelsIdentityCore();

// JWT com RS256: a chave privada (só na API) assina, a chave pública verifica.
// 1. As opções dos tokens: a secção "Jwt" do appsettings.json.
var opcoesJwt = builder.Configuration.GetSection("Jwt").Get<OpcoesJwt>()
    ?? throw new InvalidOperationException("Falta a secção 'Jwt' no appsettings.json.");
builder.Services.Configure<OpcoesJwt>(builder.Configuration.GetSection("Jwt"));

// 2. As chaves RSA: lidas da pasta Chaves, ou criadas no primeiro arranque (Singleton).
var chaves = ChavesJwt.CarregarOuCriar(Path.Combine(builder.Environment.ContentRootPath, opcoesJwt.PastaChaves));
builder.Services.AddSingleton(chaves);
builder.Services.AddScoped<TokenService>();

// 3. Em cada pedido, o JwtBearer lê "Authorization: Bearer <token>" e verifica-o.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // A assinatura, com a chave PÚBLICA, e só com o algoritmo esperado.
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = chaves.Publica,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ValidateIssuer = true,
            ValidIssuer = opcoesJwt.Emissor,
            ValidateAudience = true,
            ValidAudience = opcoesJwt.Audiencia,
            ValidateLifetime = true,
            // Sem isto o .NET tolera 5 minutos depois do "exp".
            ClockSkew = TimeSpan.FromSeconds(opcoesJwt.SegundosTolerancia)
        };
        options.Events = new JwtBearerEvents
        {
            // Token expirado: o cabeçalho diz ao frontend que deve renovar (POST api/auth/refresh).
            OnChallenge = contexto =>
            {
                if (contexto.AuthenticateFailure is SecurityTokenExpiredException)
                {
                    contexto.Response.Headers.Append("X-Token-Expirado", "true");
                }

                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.AllowAnyHeader()
            .AllowAnyMethod()
            .AllowAnyOrigin());
});

var app = builder.Build();

await Inicializacao.InicializarAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
