using System.Globalization;
using DevExpress.Blazor;
using DevExpress.Blazor.Localization;
using Microsoft.EntityFrameworkCore;
using PortalCompras.Components;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;
using PortalCompras.Enums;
using PortalCompras.Servicos;
using PortalCompras.Servicos.PreenchimentoInteligente;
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
builder.Services.AddScoped<AnexoServico>();

// Preenchimento inteligente: configuracao da IA (appsettings) e cliente HTTP da API
builder.Services.Configure<ConfiguracaoIa>(builder.Configuration.GetSection("PreenchimentoInteligente"));
builder.Services.AddHttpClient<ClienteIa>();
builder.Services.AddScoped<PreenchimentoInteligenteServico>();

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

// Download dos anexos (item da cotacao ou proposta do fornecedor)
app.MapGet("/anexos/{tipo}/{idAnexo:int}", async (TipoAnexo tipo, int idAnexo, AnexoServico anexoServico) =>
{
    var arquivo = await anexoServico.ObterArquivoAsync(tipo, idAnexo);

    return arquivo is null
        ? Results.NotFound()
        : Results.File(arquivo.Value.Conteudo, arquivo.Value.TipoConteudo, arquivo.Value.Nome);
});

app.Run();
