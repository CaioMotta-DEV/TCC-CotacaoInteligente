namespace PortalCompras.Modelos;

/// <summary>
/// Contrato da resposta da IA na leitura de planilha: onde esta a tabela de itens e qual coluna
/// e cada campo. Espelha o esquema JSON PromptsIa.EsquemaMapaPlanilha. Os valores dos itens
/// nao passam pela IA: o codigo le direto das celulas com este mapa.
/// </summary>
public class MapaPlanilha
{
    public string NmAba { get; set; } = string.Empty;
    public int NrLinhaInicial { get; set; }

    /// <summary>
    /// Ultima linha de item. Null quando o fim da tabela nao apareceu na amostra:
    /// o codigo para na primeira linha preenchida que nao e item (ex.: TOTAL).
    /// </summary>
    public int? NrLinhaFinal { get; set; }

    public ColunasPlanilha Colunas { get; set; } = new();

    /// <summary>
    /// Aliquotas e desconto gravados como fracao, sem formato de porcentagem (0,18 = 18%).
    /// </summary>
    public bool FlAliquotasEmFracao { get; set; }

    /// <summary>
    /// O titulo da coluna do preco unitario diz "com impostos/tributos". Sem informacao explicita
    /// sobre o IPI, o codigo entende que o IPI da linha esta no preco.
    /// </summary>
    public bool FlPrecoComImpostos { get; set; }

    public bool? FlIpiIncluso { get; set; }

    /// <summary>
    /// Condicoes gerais (pagamento, frete, prazo), lidas do cabecalho e do rodape da amostra.
    /// </summary>
    public DocumentoExtraido Documento { get; set; } = new();
}

/// <summary>
/// Letra da coluna de cada campo do item; null quando a planilha nao tem a coluna.
/// </summary>
public class ColunasPlanilha
{
    public string? DsProduto { get; set; }
    public string? QtOfertada { get; set; }
    public string? SgUnidade { get; set; }
    public string? VlUnitario { get; set; }
    public string? VlTotal { get; set; }
    public string? PcDesconto { get; set; }
    public string? VlDesconto { get; set; }
    public string? DsMarca { get; set; }
    public string? NrNcm { get; set; }
    public string? NrCodigoCliente { get; set; }
    public string? NrCodigoFornecedor { get; set; }
    public string? PcIcms { get; set; }
    public string? PcIpi { get; set; }
    public string? PcPis { get; set; }
    public string? PcCofins { get; set; }

    public IEnumerable<string?> Todas() =>
    [
        DsProduto, QtOfertada, SgUnidade, VlUnitario, VlTotal, PcDesconto, VlDesconto, DsMarca,
        NrNcm, NrCodigoCliente, NrCodigoFornecedor, PcIcms, PcIpi, PcPis, PcCofins
    ];
}
