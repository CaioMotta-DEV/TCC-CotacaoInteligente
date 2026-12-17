namespace PortalCompras.Modelos;

/// <summary>
/// Associacao possivel entre uma linha do orcamento que ficou sem item da cotacao e um item
/// da cotacao que ficou sem oferta. Nada e aplicado por conta propria: o fornecedor confirma
/// na janela de sugestoes e so entao o item preenchido entra na janela de resposta.
/// </summary>
public class SugestaoAssociacao
{
    /// <summary>
    /// Posicao da linha no orcamento. Sugestoes com o mesmo numero disputam a mesma linha:
    /// aceitar uma descarta as outras.
    /// </summary>
    public int NrLinha { get; set; }

    public int IdCotacaoItem { get; set; }

    /// <summary>
    /// Descricao da linha como esta no orcamento, para o fornecedor comparar com o item da cotacao.
    /// </summary>
    public string DsProdutoOrcamento { get; set; } = string.Empty;

    public decimal? QtOrcamento { get; set; }
    public string? SgUnidadeOrcamento { get; set; }
    public decimal? VlUnitarioOrcamento { get; set; }
    public int? NrPagina { get; set; }
    public int? NrLinhaPlanilha { get; set; }

    /// <summary>
    /// Copia do item da cotacao ja preenchida com a linha do orcamento, usada se o fornecedor aceitar.
    /// </summary>
    public RespostaItemModelo Item { get; set; } = new();

    /// <summary>
    /// Avisos do preenchimento desta linha, mostrados no item depois de aceita.
    /// </summary>
    public List<string> Avisos { get; set; } = [];

    /// <summary>
    /// Pendencias que deixam de valer quando a sugestao e aceita: o item sem oferta e a linha sem item.
    /// </summary>
    public List<string> PendenciasResolvidas { get; set; } = [];
}
