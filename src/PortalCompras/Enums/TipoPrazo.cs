namespace PortalCompras.Enums;

/// <summary>
/// Forma como o orcamento informa o prazo de entrega. A conversao para dias e feita no
/// PreenchimentoInteligenteServico: dias = valor informado, semanas x 7, data = dias corridos desde a emissao.
/// </summary>
public enum TipoPrazo
{
    Dias = 1,
    Semanas = 2,
    Data = 3
}
