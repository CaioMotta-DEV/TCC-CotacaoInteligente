using System.Globalization;
using DevExpress.Blazor;
using DevExpress.Blazor.Localization;
using Microsoft.EntityFrameworkCore;
using PortalCompras.Components;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;
using PortalCompras.Servicos;
using PortalCompras.Utilitarios;

var builder = WebApplication.CreateBuilder(args);

// Cultura pt-BR para datas, numeros e moeda
var culturaBrasil = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = culturaBrasil;
CultureInfo.DefaultThreadCurrentUICulture = culturaBrasil;

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDevExpressBlazor(opcoes => opcoes.SizeMode = SizeMode.Medium);
builder.Services.AddSingleton<IDxLocalizationService, LocalizacaoDevExpress>();

// Entity Framework (PostgreSQL). A fabrica cria um contexto por operacao,
// evitando concorrencia no mesmo DbContext dentro do circuito do Blazor Server.
builder.Services.AddDbContextFactory<ContextoPortal>(opcoes =>
    opcoes.UseNpgsql(builder.Configuration.GetConnectionString("PortalCompras")));

// Consultas SQL carregadas dos arquivos XML (Dados/Consultas)
builder.Services.AddSingleton<GerenciadorConsultas>();

// Servicos da aplicacao
builder.Services.AddScoped<SessaoPortal>();
builder.Services.AddScoped<CadastroServico>();
builder.Services.AddScoped<SituacaoServico>();
builder.Services.AddScoped<CotacaoServico>();
builder.Services.AddScoped<RespostaServico>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseRequestLocalization("pt-BR");
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
