using Microsoft.EntityFrameworkCore;
using PortalCompras.Dados.Entidades;

namespace PortalCompras.Dados;

/// <summary>
/// Contexto do Entity Framework. Usado para gravacoes (insert/update/delete)
/// e para executar as consultas SQL carregadas dos arquivos XML.
/// As tabelas sao criadas pelos scripts da pasta /Banco (sem migrations).
/// </summary>
public class ContextoPortal : DbContext
{
    public ContextoPortal(DbContextOptions<ContextoPortal> opcoes) : base(opcoes)
    {
    }

    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Fornecedor> Fornecedores => Set<Fornecedor>();
    public DbSet<UnidadeMedida> UnidadesMedida => Set<UnidadeMedida>();
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<CondicaoPagamento> CondicoesPagamento => Set<CondicaoPagamento>();
    public DbSet<Moeda> Moedas => Set<Moeda>();
    public DbSet<Cotacao> Cotacoes => Set<Cotacao>();
    public DbSet<CotacaoItem> CotacaoItens => Set<CotacaoItem>();
    public DbSet<CotacaoFornecedor> CotacaoFornecedores => Set<CotacaoFornecedor>();
    public DbSet<CotacaoResposta> CotacaoRespostas => Set<CotacaoResposta>();
    public DbSet<CotacaoItemAnexo> CotacaoItemAnexos => Set<CotacaoItemAnexo>();
    public DbSet<CotacaoRespostaAnexo> CotacaoRespostaAnexos => Set<CotacaoRespostaAnexo>();
    public DbSet<LogPreenchimento> LogsPreenchimento => Set<LogPreenchimento>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuracao)
    {
        // As colunas de data sao "timestamp" (sem fuso), entao o DateTime local e gravado como esta
        configuracao.Properties<DateTime>().HaveColumnType("timestamp without time zone");
        configuracao.Properties<DateTime?>().HaveColumnType("timestamp without time zone");
    }
}
