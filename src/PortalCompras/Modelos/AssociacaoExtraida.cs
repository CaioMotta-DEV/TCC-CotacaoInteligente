using PortalCompras.Enums;

namespace PortalCompras.Modelos;

/// <summary>
/// Contrato da resposta da IA na associacao das linhas da planilha que o codigo nao casou.
/// Espelha o esquema JSON PromptsIa.EsquemaAssociacao.
/// </summary>
public class AssociacaoExtraida
{
    public List<LinhaAssociada> Itens { get; set; } = [];
}

/// <summary>
/// Linha da planilha (pelo numero da linha no Excel) e o item da cotacao ao qual a IA a relacionou.
/// </summary>
public class LinhaAssociada
{
    public int NrLinha { get; set; }
    public int? IdCotacaoItem { get; set; }
    public TipoCorrespondencia? CdCorrespondencia { get; set; }
    public List<int>? IdsCotacaoItemSugeridos { get; set; }
}
