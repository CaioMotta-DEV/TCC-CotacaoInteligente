using PortalCompras.Enums;

namespace PortalCompras.Modelos;

/// <summary>
/// Fornecedor participante na janela de cadastro (consulta Cotacao.ListarFornecedoresCotacao).
/// IdCotacaoFornecedor nulo indica fornecedor adicionado e ainda nao gravado.
/// </summary>
public class CotacaoFornecedorModelo
{
    public int? IdCotacaoFornecedor { get; set; }
    public int IdFornecedor { get; set; }
    public string NmRazaoSocial { get; set; } = string.Empty;
    public string NrCnpj { get; set; } = string.Empty;
    public string? DsEmail { get; set; }
    public SituacaoParticipacao CdSituacaoParticipacao { get; set; } = SituacaoParticipacao.Pendente;
    public int QtItensRespondidos { get; set; }
}
