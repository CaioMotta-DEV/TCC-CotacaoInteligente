using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;
using PortalCompras.Dados.Entidades;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Utilitarios;

namespace PortalCompras.Servicos;

/// <summary>
/// Cotacoes da empresa logada: listagem, cadastro, edicao e exclusao.
/// Leituras pelas consultas de Cotacao.xml; gravacoes pelo Entity Framework.
/// </summary>
public class CotacaoServico : ServicoBase
{
    private readonly SessaoPortal _sessao;
    private readonly SituacaoServico _situacaoServico;

    public CotacaoServico(
        IDbContextFactory<ContextoPortal> fabricaContexto,
        GerenciadorConsultas consultas,
        SessaoPortal sessao,
        SituacaoServico situacaoServico)
        : base(fabricaContexto, consultas)
    {
        _sessao = sessao;
        _situacaoServico = situacaoServico;
    }

    protected override string Modulo => "Cotacao";

    public async Task<List<CotacaoResumo>> ListarCotacoesAsync(FiltroCotacao filtro)
    {
        await _situacaoServico.AtualizarCotacoesVencidasAsync();

        var pesquisa = string.IsNullOrWhiteSpace(filtro.Pesquisa) ? null : filtro.Pesquisa.Trim();

        return await ConsultarAsync<CotacaoResumo>("ListarCotacoes",
            Parametro("id_empresa", _sessao.IdEmpresa, NpgsqlDbType.Integer),
            Parametro("ds_pesquisa", pesquisa, NpgsqlDbType.Text),
            Parametro("cd_situacao", (int?)filtro.Situacao, NpgsqlDbType.Integer),
            Parametro("dt_inicial", filtro.DataInicial?.Date, NpgsqlDbType.Timestamp),
            Parametro("dt_final", filtro.DataFinal?.Date, NpgsqlDbType.Timestamp));
    }

    /// <summary>
    /// Modelo inicial de uma nova cotacao: abre agora e encerra em 7 dias as 18h.
    /// </summary>
    public CotacaoFormulario CriarNovaCotacao()
    {
        var agora = DateTime.Now;

        return new CotacaoFormulario
        {
            NrAno = agora.Year,
            DtAbertura = new DateTime(agora.Year, agora.Month, agora.Day, agora.Hour, agora.Minute, 0),
            DtEncerramento = agora.Date.AddDays(7).AddHours(18)
        };
    }

    public async Task<CotacaoFormulario?> ObterCotacaoAsync(int idCotacao)
    {
        var cotacao = await ConsultarPrimeiroAsync<CotacaoFormulario>("ObterCotacao",
            Parametro("id_cotacao", idCotacao, NpgsqlDbType.Integer),
            Parametro("id_empresa", _sessao.IdEmpresa, NpgsqlDbType.Integer));

        if (cotacao is null)
            return null;

        cotacao.Itens = await ConsultarAsync<CotacaoItemModelo>("ListarItensCotacao",
            Parametro("id_cotacao", idCotacao, NpgsqlDbType.Integer));

        cotacao.Fornecedores = await ConsultarAsync<CotacaoFornecedorModelo>("ListarFornecedoresCotacao",
            Parametro("id_cotacao", idCotacao, NpgsqlDbType.Integer));

        return cotacao;
    }

    /// <summary>
    /// Valida a cotacao antes de salvar. Retorna a lista de erros (vazia = valida).
    /// </summary>
    public List<string> ValidarCotacao(CotacaoFormulario modelo)
    {
        var erros = new List<string>();

        if (string.IsNullOrWhiteSpace(modelo.DsCotacao))
            erros.Add(Mensagens.DescricaoObrigatoria);

        if (modelo.DtEncerramento <= modelo.DtAbertura)
            erros.Add(Mensagens.EncerramentoInvalido);

        if (modelo.EhNova && modelo.DtEncerramento <= DateTime.Now)
            erros.Add(Mensagens.EncerramentoNoPassado);

        if (modelo.Itens.Count == 0)
            erros.Add(Mensagens.ItemObrigatorio);

        if (modelo.Fornecedores.Count == 0)
            erros.Add(Mensagens.FornecedorObrigatorio);

        return erros;
    }

    /// <summary>
    /// Grava a cotacao (inclusao ou alteracao) e retorna o numero formatado.
    /// </summary>
    public async Task<string> SalvarCotacaoAsync(CotacaoFormulario modelo)
    {
        await using var contexto = await CriarContextoAsync();

        var cotacao = modelo.EhNova
            ? await CriarEntidadeCotacaoAsync(contexto, modelo)
            : await contexto.Cotacoes
                .Include(c => c.Itens)
                .Include(c => c.Fornecedores)
                .FirstOrDefaultAsync(c => c.IdCotacao == modelo.IdCotacao && c.IdEmpresa == _sessao.IdEmpresa)
              ?? throw new InvalidOperationException(Mensagens.CotacaoNaoEncontrada);

        cotacao.DsCotacao = modelo.DsCotacao.Trim();
        cotacao.NmComprador = modelo.NmComprador?.Trim();
        cotacao.DsObservacao = modelo.DsObservacao?.Trim();
        cotacao.DtAbertura = modelo.DtAbertura;
        cotacao.DtEncerramento = modelo.DtEncerramento;

        SincronizarItens(cotacao, modelo.Itens);
        SincronizarFornecedores(cotacao, modelo.Fornecedores);

        await contexto.SaveChangesAsync();

        // Itens ou fornecedores alterados podem mudar a situacao da cotacao
        await _situacaoServico.RecalcularAsync(cotacao.IdCotacao);

        return Formatacao.NumeroCotacao(cotacao.NrCotacao, cotacao.NrAno);
    }

    public async Task ExcluirCotacaoAsync(int idCotacao)
    {
        await using var contexto = await CriarContextoAsync();

        // Itens, fornecedores e respostas sao removidos pelo ON DELETE CASCADE do banco
        await contexto.Cotacoes
            .Where(c => c.IdCotacao == idCotacao && c.IdEmpresa == _sessao.IdEmpresa)
            .ExecuteDeleteAsync();
    }

    private async Task<Cotacao> CriarEntidadeCotacaoAsync(ContextoPortal contexto, CotacaoFormulario modelo)
    {
        var ano = DateTime.Now.Year;

        var proximoNumero = await ConsultarPrimeiroAsync<int>("ObterProximoNumero",
            Parametro("id_empresa", _sessao.IdEmpresa, NpgsqlDbType.Integer),
            Parametro("nr_ano", ano, NpgsqlDbType.Integer));

        var cotacao = new Cotacao
        {
            IdEmpresa = _sessao.IdEmpresa,
            NrCotacao = proximoNumero,
            NrAno = ano
        };

        contexto.Cotacoes.Add(cotacao);
        return cotacao;
    }

    /// <summary>
    /// Remove os itens excluidos na tela, atualiza os existentes e inclui os novos.
    /// </summary>
    private static void SincronizarItens(Cotacao cotacao, List<CotacaoItemModelo> itensTela)
    {
        var idsMantidos = itensTela.Where(i => i.IdCotacaoItem.HasValue).Select(i => i.IdCotacaoItem!.Value).ToHashSet();
        cotacao.Itens.RemoveAll(i => !idsMantidos.Contains(i.IdCotacaoItem));

        foreach (var itemTela in itensTela)
        {
            var item = cotacao.Itens.FirstOrDefault(i => itemTela.IdCotacaoItem.HasValue && i.IdCotacaoItem == itemTela.IdCotacaoItem);

            if (item is null)
            {
                item = new CotacaoItem();
                cotacao.Itens.Add(item);
            }

            item.NrSequencia = itemTela.NrSequencia;
            item.IdProduto = itemTela.IdProduto;
            item.IdUnidadeMedida = itemTela.IdUnidadeMedida;
            item.QtSolicitada = itemTela.QtSolicitada;
            item.VlPrevisto = itemTela.VlPrevisto;
            item.DsAplicacao = itemTela.DsAplicacao?.Trim();
        }
    }

    /// <summary>
    /// Remove os fornecedores retirados na tela e inclui os novos (situacao inicial: pendente).
    /// </summary>
    private static void SincronizarFornecedores(Cotacao cotacao, List<CotacaoFornecedorModelo> fornecedoresTela)
    {
        var idsTela = fornecedoresTela.Select(f => f.IdFornecedor).ToHashSet();
        cotacao.Fornecedores.RemoveAll(f => !idsTela.Contains(f.IdFornecedor));

        foreach (var idFornecedor in idsTela.Where(id => cotacao.Fornecedores.All(f => f.IdFornecedor != id)))
        {
            cotacao.Fornecedores.Add(new CotacaoFornecedor
            {
                IdFornecedor = idFornecedor,
                DtEnvio = DateTime.Now
            });
        }
    }
}
