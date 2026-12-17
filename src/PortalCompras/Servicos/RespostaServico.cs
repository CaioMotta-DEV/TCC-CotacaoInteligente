using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;
using PortalCompras.Dados.Entidades;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Utilitarios;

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

    /// <summary>
    /// Itens da cotacao com a resposta do fornecedor. Itens ainda pendentes recebem os valores padrao
    /// (moeda, NCM do produto e modo dos impostos), que so sao gravados se o fornecedor responder.
    /// </summary>
    public async Task<List<RespostaItemModelo>> ListarItensAsync(int idCotacaoFornecedor)
    {
        var itens = await ConsultarAsync<RespostaItemModelo>("ListarItensResposta",
            Parametro("id_cotacao_fornecedor", idCotacaoFornecedor, NpgsqlDbType.Integer));

        var idMoedaPadrao = (await ConsultarAsync<int>("ObterIdMoedaPadrao")).FirstOrDefault();

        foreach (var item in itens.Where(i => i.IdCotacaoResposta is null))
            item.AplicarPadroes(idMoedaPadrao == 0 ? null : idMoedaPadrao);

        return itens;
    }

    /// <summary>
    /// Valida os itens da janela de resposta. Em lote, itens sem valor ficam pendentes;
    /// os itens com valor precisam dos campos obrigatorios.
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

        foreach (var item in itens.Where(i => i.VlUnitario > 0))
            erros.AddRange(ValidarCamposObrigatorios(item));

        return erros;
    }

    /// <summary>
    /// Nomes dos campos obrigatorios ainda vazios no item (usado tambem pelo Preenchimento inteligente).
    /// </summary>
    public static List<string> ListarCamposObrigatoriosAusentes(RespostaItemModelo item)
    {
        var faltantes = new List<string>();

        if (!(item.QtOfertada > 0)) faltantes.Add("quantidade");
        if (item.IdUnidadeOfertada is null) faltantes.Add("unidade de medida");
        if (item.IdMoeda is null) faltantes.Add("moeda");
        if (item.IdCondicaoPagamento is null) faltantes.Add("condição de pagamento");
        if (string.IsNullOrWhiteSpace(item.NrNcm)) faltantes.Add("NCM");
        if (item.CdTipoDesconto is null) faltantes.Add("tipo de desconto");
        if (item.VlDesconto is null) faltantes.Add("desconto");
        if (item.QtPrazoEntrega is null) faltantes.Add("prazo de entrega");

        return faltantes;
    }

    private static IEnumerable<string> ValidarCamposObrigatorios(RespostaItemModelo item)
    {
        var faltantes = ListarCamposObrigatoriosAusentes(item);

        if (faltantes.Count > 0)
            yield return string.Format(Mensagens.CamposObrigatoriosItem, item.NrSequencia, string.Join(", ", faltantes));

        if (!string.IsNullOrWhiteSpace(item.NrNcm) && !Formatacao.NcmValido(item.NrNcm))
            yield return string.Format(Mensagens.NcmInvalido, item.NrSequencia);

        if (item.CdTipoDesconto == TipoDesconto.Percentual && item.VlDesconto > 100)
            yield return string.Format(Mensagens.DescontoPercentualInvalido, item.NrSequencia);

        if (item.CdTipoDesconto == TipoDesconto.Valor && item.VlDesconto > item.VlSubtotal)
            yield return string.Format(Mensagens.DescontoMaiorQueTotal, item.NrSequencia);

        var impostosSemModo = new List<string>();
        if (item.PcIcms > 0 && item.CdModoIcms is null) impostosSemModo.Add("ICMS");
        if (item.PcPis > 0 && item.CdModoPis is null) impostosSemModo.Add("PIS");
        if (item.PcCofins > 0 && item.CdModoCofins is null) impostosSemModo.Add("COFINS");
        if (item.PcIpi > 0 && item.CdModoIpi is null) impostosSemModo.Add("IPI");

        if (impostosSemModo.Count > 0)
            yield return string.Format(Mensagens.ModoImpostoObrigatorio, item.NrSequencia, string.Join(", ", impostosSemModo));
    }

    /// <summary>
    /// Imposto isento nao tem aliquota.
    /// </summary>
    private static decimal? AliquotaConformeModo(decimal? aliquota, ModoImposto? modo) =>
        modo == ModoImposto.Isento ? null : aliquota;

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

            resposta.QtOfertada = item.QtOfertada;
            resposta.IdUnidadeMedida = item.IdUnidadeOfertada;
            resposta.IdMoeda = item.IdMoeda;
            resposta.VlUnitario = item.VlUnitario;
            resposta.CdOrigemMaterial = item.CdOrigemMaterial;
            resposta.NrNcm = Formatacao.Ncm(item.NrNcm);
            resposta.DsMarca = item.DsMarca?.Trim();
            resposta.DsModelo = item.DsModelo?.Trim();
            resposta.QtPrazoEntrega = item.QtPrazoEntrega;
            resposta.IdCondicaoPagamento = item.IdCondicaoPagamento;
            resposta.CdTipoFrete = item.CdTipoFrete;
            resposta.VlFrete = item.VlFrete;
            resposta.VlSeguro = item.VlSeguro;
            resposta.CdTipoDesconto = item.CdTipoDesconto;
            resposta.VlDesconto = item.VlDesconto;
            resposta.FlIcmsSt = item.FlIcmsSt;
            resposta.PcBaseIcms = item.PcBaseIcms;
            resposta.PcIcms = AliquotaConformeModo(item.PcIcms, item.CdModoIcms);
            resposta.CdModoIcms = item.CdModoIcms;
            resposta.PcPis = AliquotaConformeModo(item.PcPis, item.CdModoPis);
            resposta.CdModoPis = item.CdModoPis;
            resposta.PcCofins = AliquotaConformeModo(item.PcCofins, item.CdModoCofins);
            resposta.CdModoCofins = item.CdModoCofins;
            resposta.PcIpi = AliquotaConformeModo(item.PcIpi, item.CdModoIpi);
            resposta.CdModoIpi = item.CdModoIpi;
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

        resposta.QtOfertada = null;
        resposta.IdUnidadeMedida = null;
        resposta.IdMoeda = null;
        resposta.VlUnitario = null;
        resposta.CdOrigemMaterial = null;
        resposta.NrNcm = null;
        resposta.DsMarca = null;
        resposta.DsModelo = null;
        resposta.QtPrazoEntrega = null;
        resposta.IdCondicaoPagamento = null;
        resposta.CdTipoFrete = null;
        resposta.VlFrete = null;
        resposta.VlSeguro = null;
        resposta.CdTipoDesconto = null;
        resposta.VlDesconto = null;
        resposta.FlIcmsSt = false;
        resposta.PcBaseIcms = null;
        resposta.PcIcms = null;
        resposta.CdModoIcms = null;
        resposta.PcPis = null;
        resposta.CdModoPis = null;
        resposta.PcCofins = null;
        resposta.CdModoCofins = null;
        resposta.PcIpi = null;
        resposta.CdModoIpi = null;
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
