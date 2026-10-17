using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;
using PortalCompras.Dados.Entidades;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;

namespace PortalCompras.Servicos;

/// <summary>
/// Resposta da cotacao pelo fornecedor: responder itens, declinar itens e nao participar.
/// </summary>
public class RespostaServico : ServicoBase
{
    private readonly SituacaoServico _situacaoServico;

    public RespostaServico(
        IDbContextFactory<ContextoPortal> fabricaContexto,
        GerenciadorConsultas consultas,
        SituacaoServico situacaoServico)
        : base(fabricaContexto, consultas)
    {
        _situacaoServico = situacaoServico;
    }

    protected override string Modulo => "Resposta";

    public async Task<ParticipacaoCotacao?> ObterParticipacaoAsync(int idCotacaoFornecedor)
    {
        await _situacaoServico.AtualizarCotacoesVencidasAsync();

        return await ConsultarPrimeiroAsync<ParticipacaoCotacao>("ObterParticipacao",
            Parametro("id_cotacao_fornecedor", idCotacaoFornecedor, NpgsqlDbType.Integer));
    }

    public Task<List<RespostaItemModelo>> ListarItensAsync(int idCotacaoFornecedor) =>
        ConsultarAsync<RespostaItemModelo>("ListarItensResposta",
            Parametro("id_cotacao_fornecedor", idCotacaoFornecedor, NpgsqlDbType.Integer));

    /// <summary>
    /// Valida os itens da janela de resposta. Em lote, itens sem valor ficam pendentes.
    /// </summary>
    public List<string> ValidarRespostas(List<RespostaItemModelo> itens, bool respostaEmLote)
    {
        var erros = new List<string>();

        if (respostaEmLote)
        {
            if (!itens.Any(i => i.VlUnitario > 0))
                erros.Add(Mensagens.NenhumValorInformado);
        }
        else
        {
            erros.AddRange(itens
                .Where(i => !(i.VlUnitario > 0))
                .Select(i => string.Format(Mensagens.ValorUnitarioObrigatorio, i.NrSequencia)));
        }

        return erros;
    }

    /// <summary>
    /// Grava (inclui ou atualiza) as respostas dos itens com valor unitario informado.
    /// Retorna a quantidade de itens gravados.
    /// </summary>
    public async Task<int> SalvarRespostasAsync(int idCotacaoFornecedor, List<RespostaItemModelo> itens)
    {
        var participacao = await GarantirRespostaPermitidaAsync(idCotacaoFornecedor);
        var itensComValor = itens.Where(i => i.VlUnitario > 0).ToList();

        await using var contexto = await CriarContextoAsync();

        foreach (var item in itensComValor)
        {
            var resposta = await ObterOuCriarRespostaAsync(contexto, idCotacaoFornecedor, item.IdCotacaoItem);

            resposta.VlUnitario = item.VlUnitario;
            resposta.DsMarca = item.DsMarca?.Trim();
            resposta.DsModelo = item.DsModelo?.Trim();
            resposta.QtPrazoEntrega = item.QtPrazoEntrega;
            resposta.IdCondicaoPagamento = item.IdCondicaoPagamento;
            resposta.VlFrete = item.VlFrete;
            resposta.PcIcms = item.PcIcms;
            resposta.PcIpi = item.PcIpi;
            resposta.DsObservacao = item.DsObservacao?.Trim();
            resposta.FlDeclinado = false;
            resposta.DtResposta = DateTime.Now;
        }

        await contexto.SaveChangesAsync();
        await _situacaoServico.RecalcularAsync(participacao.IdCotacao);

        return itensComValor.Count;
    }

    /// <summary>
    /// Marca o item como declinado (fornecedor nao vai ofertar este item).
    /// </summary>
    public async Task DeclinarItemAsync(int idCotacaoFornecedor, int idCotacaoItem)
    {
        var participacao = await GarantirRespostaPermitidaAsync(idCotacaoFornecedor);

        await using var contexto = await CriarContextoAsync();
        var resposta = await ObterOuCriarRespostaAsync(contexto, idCotacaoFornecedor, idCotacaoItem);

        resposta.VlUnitario = null;
        resposta.DsMarca = null;
        resposta.DsModelo = null;
        resposta.QtPrazoEntrega = null;
        resposta.IdCondicaoPagamento = null;
        resposta.VlFrete = null;
        resposta.PcIcms = null;
        resposta.PcIpi = null;
        resposta.DsObservacao = null;
        resposta.FlDeclinado = true;
        resposta.DtResposta = DateTime.Now;

        await contexto.SaveChangesAsync();
        await _situacaoServico.RecalcularAsync(participacao.IdCotacao);
    }

    /// <summary>
    /// Desfaz o declinio do item, voltando-o para pendente.
    /// </summary>
    public async Task ReabrirItemAsync(int idCotacaoFornecedor, int idCotacaoItem)
    {
        var participacao = await GarantirRespostaPermitidaAsync(idCotacaoFornecedor);

        await using var contexto = await CriarContextoAsync();
        await contexto.CotacaoRespostas
            .Where(r => r.IdCotacaoFornecedor == idCotacaoFornecedor && r.IdCotacaoItem == idCotacaoItem)
            .ExecuteDeleteAsync();

        await _situacaoServico.RecalcularAsync(participacao.IdCotacao);
    }

    /// <summary>
    /// Registra que o fornecedor nao vai participar da cotacao.
    /// </summary>
    public async Task NaoParticiparAsync(int idCotacaoFornecedor)
    {
        var participacao = await GarantirRespostaPermitidaAsync(idCotacaoFornecedor);

        await using var contexto = await CriarContextoAsync();
        await contexto.CotacaoFornecedores
            .Where(cf => cf.IdCotacaoFornecedor == idCotacaoFornecedor)
            .ExecuteUpdateAsync(atualizacao => atualizacao
                .SetProperty(cf => cf.CdSituacaoParticipacao, SituacaoParticipacao.Declinada)
                .SetProperty(cf => cf.DtResposta, DateTime.Now));

        await _situacaoServico.RecalcularAsync(participacao.IdCotacao);
    }

    /// <summary>
    /// Impede gravacoes quando a cotacao ja esta em analise ou o fornecedor declinou.
    /// </summary>
    private async Task<ParticipacaoCotacao> GarantirRespostaPermitidaAsync(int idCotacaoFornecedor)
    {
        var participacao = await ObterParticipacaoAsync(idCotacaoFornecedor)
            ?? throw new InvalidOperationException(Mensagens.ParticipacaoNaoEncontrada);

        if (participacao.CdSituacaoParticipacao == SituacaoParticipacao.Declinada)
            throw new InvalidOperationException(Mensagens.ParticipacaoDeclinada);

        if (participacao.CdSituacao == SituacaoCotacao.EmAnalise)
            throw new InvalidOperationException(Mensagens.CotacaoEmAnalise);

        return participacao;
    }

    private static async Task<CotacaoResposta> ObterOuCriarRespostaAsync(ContextoPortal contexto, int idCotacaoFornecedor, int idCotacaoItem)
    {
        var resposta = await contexto.CotacaoRespostas
            .FirstOrDefaultAsync(r => r.IdCotacaoFornecedor == idCotacaoFornecedor && r.IdCotacaoItem == idCotacaoItem);

        if (resposta is null)
        {
            resposta = new CotacaoResposta
            {
                IdCotacaoFornecedor = idCotacaoFornecedor,
                IdCotacaoItem = idCotacaoItem
            };
            contexto.CotacaoRespostas.Add(resposta);
        }

        return resposta;
    }
}
