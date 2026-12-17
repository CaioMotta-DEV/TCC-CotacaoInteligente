using PortalCompras.Enums;

namespace PortalCompras.Modelos;

/// <summary>
/// Contrato da resposta da IA no Preenchimento inteligente. Espelha o esquema JSON
/// PromptsIa.EsquemaOrcamento: a API obriga o modelo a responder exatamente nesse formato.
/// Campo nulo = o documento nao informa.
/// </summary>
public class OrcamentoExtraido
{
    public DocumentoExtraido Documento { get; set; } = new();
    public List<ItemExtraido> Itens { get; set; } = [];
}

/// <summary>
/// Dados gerais do orcamento, que valem para todos os itens.
/// </summary>
public class DocumentoExtraido
{
    public string? NrOrcamento { get; set; }
    public string? DtEmissao { get; set; }
    public string? DsCondicaoPagamento { get; set; }
    public int? IdCondicaoPagamento { get; set; }
    public int? CdTipoFrete { get; set; }
    public decimal? VlFrete { get; set; }
    public PrazoExtraido? Prazo { get; set; }
}

/// <summary>
/// Item ofertado no orcamento e o item da cotacao ao qual a IA o relacionou.
/// </summary>
public class ItemExtraido
{
    public int? IdCotacaoItem { get; set; }
    public TipoCorrespondencia? CdCorrespondencia { get; set; }
    public string? NrCodigoFornecedor { get; set; }
    public string DsProduto { get; set; } = string.Empty;
    public decimal? QtOfertada { get; set; }
    public string? SgUnidade { get; set; }
    public decimal? VlUnitario { get; set; }
    public decimal? VlTotal { get; set; }
    public decimal? PcDesconto { get; set; }
    public string? DsMarca { get; set; }
    public string? NrNcm { get; set; }
    public int? CdOrigemMaterial { get; set; }
    public decimal? PcIcms { get; set; }
    public decimal? PcIpi { get; set; }
    public bool? FlIpiIncluso { get; set; }
    public decimal? PcPis { get; set; }
    public decimal? PcCofins { get; set; }
    public PrazoExtraido? Prazo { get; set; }
    public string? DsObservacao { get; set; }
    public int? NrPagina { get; set; }

    /// <summary>
    /// So na planilha (fora do esquema da IA): linha do Excel e codigo do material do cliente,
    /// usado para casar com o codigo interno do item da cotacao antes de chamar a IA.
    /// </summary>
    public int? NrLinhaPlanilha { get; set; }
    public string? NrCodigoCliente { get; set; }

    /// <summary>
    /// Itens da cotacao que podem ser esta linha, do mais provavel para o menos provavel.
    /// So vem preenchido quando IdCotacaoItem e null: a IA nao associou, mas viu semelhanca.
    /// </summary>
    public List<int>? IdsCotacaoItemSugeridos { get; set; }
}

/// <summary>
/// Prazo como esta no documento. Em faixa ("20 a 25 dias") a IA ja devolve o maior valor.
/// </summary>
public class PrazoExtraido
{
    public TipoPrazo CdTipo { get; set; }
    public decimal? QtValor { get; set; }
    public string? DtEntrega { get; set; }
}
