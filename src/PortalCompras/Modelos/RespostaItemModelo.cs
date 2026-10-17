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
    public string? NrNcm { get; set; }
    public string SgUnidade { get; set; } = string.Empty;
    public decimal QtSolicitada { get; set; }
    public string? DsAplicacao { get; set; }

    public int? IdCotacaoResposta { get; set; }
    public decimal? VlUnitario { get; set; }
    public string? DsMarca { get; set; }
    public string? DsModelo { get; set; }
    public int? QtPrazoEntrega { get; set; }
    public int? IdCondicaoPagamento { get; set; }
    public decimal? VlFrete { get; set; }
    public decimal? PcIcms { get; set; }
    public decimal? PcIpi { get; set; }
    public string? DsObservacao { get; set; }
    public bool? FlDeclinado { get; set; }

    public SituacaoRespostaItem Situacao =>
        IdCotacaoResposta is null ? SituacaoRespostaItem.Pendente
        : FlDeclinado == true ? SituacaoRespostaItem.Declinado
        : SituacaoRespostaItem.Respondido;

    public decimal VlTotal => QtSolicitada * (VlUnitario ?? 0) + (VlFrete ?? 0);

    public string Titulo => $"{QtSolicitada:N3} {SgUnidade} - {NrCodigoInterno} - {DsProduto}";

    /// <summary>
    /// Copia usada pela janela de resposta, para que o cancelamento nao altere a tela.
    /// </summary>
    public RespostaItemModelo Copiar() => (RespostaItemModelo)MemberwiseClone();
}
