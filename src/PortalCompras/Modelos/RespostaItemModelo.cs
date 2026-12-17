using PortalCompras.Enums;

namespace PortalCompras.Modelos;

/// <summary>
/// Item da cotacao com a resposta do fornecedor (consulta Resposta.ListarItensResposta).
/// Os campos de resposta ficam nulos enquanto o item nao foi respondido.
/// </summary>
public class RespostaItemModelo
{
    public int IdCotacaoItem { get; set; }
    public int NrSequencia { get; set; }
    public string NrCodigoInterno { get; set; } = string.Empty;
    public string DsProduto { get; set; } = string.Empty;
    public string? NrNcmProduto { get; set; }
    public int IdUnidadeSolicitada { get; set; }
    public string SgUnidade { get; set; } = string.Empty;
    public string DsUnidade { get; set; } = string.Empty;
    public decimal QtSolicitada { get; set; }
    public string? DsAplicacao { get; set; }
    public int QtAnexosItem { get; set; }
    public int QtAnexosProposta { get; set; }

    public int? IdCotacaoResposta { get; set; }
    public int? IdUnidadeOfertada { get; set; }
    public decimal? QtOfertada { get; set; }
    public int? IdMoeda { get; set; }
    public decimal? VlUnitario { get; set; }
    public OrigemMaterial? CdOrigemMaterial { get; set; }
    public string? NrNcm { get; set; }
    public string? DsMarca { get; set; }
    public string? DsModelo { get; set; }
    public int? QtPrazoEntrega { get; set; }
    public int? IdCondicaoPagamento { get; set; }
    public TipoFrete? CdTipoFrete { get; set; }
    public decimal? VlFrete { get; set; }
    public decimal? VlSeguro { get; set; }
    public TipoDesconto? CdTipoDesconto { get; set; }
    public decimal? VlDesconto { get; set; }
    public bool FlIcmsSt { get; set; }
    public decimal? PcBaseIcms { get; set; }
    public decimal? PcIcms { get; set; }
    public ModoImposto? CdModoIcms { get; set; }
    public decimal? PcPis { get; set; }
    public ModoImposto? CdModoPis { get; set; }
    public decimal? PcCofins { get; set; }
    public ModoImposto? CdModoCofins { get; set; }
    public decimal? PcIpi { get; set; }
    public ModoImposto? CdModoIpi { get; set; }
    public string? DsObservacao { get; set; }
    public bool? FlDeclinado { get; set; }

    public SituacaoRespostaItem Situacao =>
        IdCotacaoResposta is null ? SituacaoRespostaItem.Pendente
        : FlDeclinado == true ? SituacaoRespostaItem.Declinado
        : SituacaoRespostaItem.Respondido;

    public decimal VlSubtotal => (QtOfertada ?? 0) * (VlUnitario ?? 0);

    public decimal VlDescontoCalculado => CdTipoDesconto == TipoDesconto.Percentual
        ? Math.Round(VlSubtotal * (VlDesconto ?? 0) / 100, 2)
        : VlDesconto ?? 0;

    /// <summary>
    /// Impostos marcados como "Nao incluso": nao estao no valor unitario e sao somados ao total.
    /// O ICMS usa a base de calculo informada (100% quando vazia).
    /// </summary>
    public decimal VlImpostosAcrescidos
    {
        get
        {
            var baseCalculo = VlSubtotal - VlDescontoCalculado;
            decimal Acrescimo(ModoImposto? modo, decimal? aliquota, decimal percentualBase = 100) =>
                modo == ModoImposto.NaoIncluso ? baseCalculo * percentualBase / 100 * (aliquota ?? 0) / 100 : 0;

            return Math.Round(
                Acrescimo(CdModoIcms, PcIcms, PcBaseIcms ?? 100) +
                Acrescimo(CdModoPis, PcPis) +
                Acrescimo(CdModoCofins, PcCofins) +
                Acrescimo(CdModoIpi, PcIpi), 2);
        }
    }

    public decimal VlTotal =>
        VlSubtotal - VlDescontoCalculado + VlImpostosAcrescidos + (VlFrete ?? 0) + (VlSeguro ?? 0);

    public string Titulo => $"{QtSolicitada:N3} {SgUnidade} - {NrCodigoInterno} - {DsProduto}";

    /// <summary>
    /// Valores iniciais de um item ainda sem resposta: quantidade e unidade solicitadas, moeda padrao,
    /// NCM do produto, desconto zerado e o modo usual de cada imposto (ICMS, PIS e COFINS no preco; IPI por fora).
    /// </summary>
    public void AplicarPadroes(int? idMoedaPadrao)
    {
        QtOfertada = QtSolicitada;
        IdUnidadeOfertada = IdUnidadeSolicitada;
        IdMoeda = idMoedaPadrao;
        NrNcm = NrNcmProduto;
        CdTipoDesconto = TipoDesconto.Valor;
        VlDesconto = 0;
        FlIcmsSt = false;
        PcBaseIcms = 100;
        CdModoIcms = ModoImposto.Incluso;
        CdModoPis = ModoImposto.Incluso;
        CdModoCofins = ModoImposto.Incluso;
        CdModoIpi = ModoImposto.NaoIncluso;
    }

    /// <summary>
    /// Copia usada pela janela de resposta, para que o cancelamento nao altere a tela.
    /// </summary>
    public RespostaItemModelo Copiar() => (RespostaItemModelo)MemberwiseClone();
}
