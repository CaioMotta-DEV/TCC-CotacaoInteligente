namespace PortalCompras.Modelos;

/// <summary>
/// Resultado do Preenchimento inteligente: itens preenchidos (ainda nao gravados) e o que o
/// fornecedor precisa revisar. Os avisos por item ficam fora do RespostaItemModelo porque
/// ele tambem e usado no mapeamento das consultas SQL.
/// </summary>
public class ResultadoPreenchimento
{
    public string NmArquivo { get; set; } = string.Empty;
    public List<RespostaItemModelo> Itens { get; set; } = [];

    /// <summary>
    /// Pendencias gerais: itens sem oferta, itens do orcamento sem correspondencia, condicoes nao identificadas.
    /// </summary>
    public List<string> Pendencias { get; set; } = [];

    /// <summary>
    /// Associacoes possiveis entre linhas do orcamento sem item e itens da cotacao sem oferta,
    /// para o fornecedor confirmar uma a uma. A lista e compartilhada com a janela de sugestoes,
    /// que remove as sugestoes ja resolvidas.
    /// </summary>
    public List<SugestaoAssociacao> Sugestoes { get; set; } = [];

    /// <summary>
    /// Avisos de cada item, pela chave IdCotacaoItem.
    /// </summary>
    public Dictionary<int, List<string>> AvisosPorItem { get; set; } = [];

    public int QtItensPreenchidos { get; set; }
    public int QtTokensEntrada { get; set; }
    public int QtTokensSaida { get; set; }
    public TimeSpan Duracao { get; set; }

    public void AdicionarAviso(int idCotacaoItem, string aviso)
    {
        if (!AvisosPorItem.TryGetValue(idCotacaoItem, out var avisos))
            AvisosPorItem[idCotacaoItem] = avisos = [];

        avisos.Add(aviso);
    }
}
