using PortalCompras.Enums;
using PortalCompras.Utilitarios;

namespace PortalCompras.Modelos;

/// <summary>
/// Linha da grid de cotacoes (consulta Cotacao.ListarCotacoes).
/// </summary>
public class CotacaoResumo
{
    public int IdCotacao { get; set; }
    public int NrCotacao { get; set; }
    public int NrAno { get; set; }
    public string DsCotacao { get; set; } = string.Empty;
    public string? NmComprador { get; set; }
    public DateTime DtAbertura { get; set; }
    public DateTime DtEncerramento { get; set; }
    public SituacaoCotacao CdSituacao { get; set; }
    public int QtItens { get; set; }
    public int QtFornecedores { get; set; }
    public int QtRetornos { get; set; }

    public string NumeroFormatado => Formatacao.NumeroCotacao(NrCotacao, NrAno);
    public string Retornos => $"{QtRetornos} de {QtFornecedores}";
}
