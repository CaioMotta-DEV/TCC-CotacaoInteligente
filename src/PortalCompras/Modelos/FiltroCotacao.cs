using PortalCompras.Enums;

namespace PortalCompras.Modelos;

/// <summary>
/// Campos de filtragem da grid de cotacoes. Valor nulo = sem filtro.
/// </summary>
public class FiltroCotacao
{
    public string? Pesquisa { get; set; }
    public SituacaoCotacao? Situacao { get; set; }
    public DateTime? DataInicial { get; set; }
    public DateTime? DataFinal { get; set; }
}
