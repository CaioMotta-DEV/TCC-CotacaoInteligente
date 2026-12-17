namespace PortalCompras.Modelos;

/// <summary>
/// Item da cotacao na janela de cadastro (consulta Cotacao.ListarItensCotacao).
/// IdCotacaoItem nulo indica item novo, ainda nao gravado.
/// </summary>
public class CotacaoItemModelo
{
    public int? IdCotacaoItem { get; set; }
    public int NrSequencia { get; set; }
    public int IdProduto { get; set; }
    public string NrCodigoInterno { get; set; } = string.Empty;
    public string DsProduto { get; set; } = string.Empty;
    public int IdUnidadeMedida { get; set; }
    public string SgUnidade { get; set; } = string.Empty;
    public decimal QtSolicitada { get; set; }
    public decimal? VlPrevisto { get; set; }
    public string? DsAplicacao { get; set; }
    public int QtAnexos { get; set; }

    public string Produto => $"{NrCodigoInterno} - {DsProduto}";
}
