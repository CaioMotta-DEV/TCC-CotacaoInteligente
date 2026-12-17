using PortalCompras.Enums;
using PortalCompras.Utilitarios;

namespace PortalCompras.Modelos;

/// <summary>
/// Cabecalho da tela de resposta do fornecedor (consulta Resposta.ObterParticipacao).
/// </summary>
public class ParticipacaoCotacao
{
    public int IdCotacaoFornecedor { get; set; }
    public int IdCotacao { get; set; }
    public int IdFornecedor { get; set; }
    public string NmFornecedor { get; set; } = string.Empty;
    public SituacaoParticipacao CdSituacaoParticipacao { get; set; }
    public int NrCotacao { get; set; }
    public int NrAno { get; set; }
    public string DsCotacao { get; set; } = string.Empty;
    public string? NmComprador { get; set; }
    public string? DsObservacao { get; set; }
    public DateTime DtAbertura { get; set; }
    public DateTime DtEncerramento { get; set; }
    public SituacaoCotacao CdSituacao { get; set; }
    public string NmEmpresa { get; set; } = string.Empty;
    public string NrCnpjEmpresa { get; set; } = string.Empty;
    public string? DsEnderecoEmpresa { get; set; }
    public string? NmCidadeEmpresa { get; set; }
    public string? SgUfEmpresa { get; set; }
    public string? NrCepEmpresa { get; set; }

    public string NumeroFormatado => Formatacao.NumeroCotacao(NrCotacao, NrAno);

    /// <summary>
    /// Local de entrega dos itens (endereco da empresa compradora), em duas linhas.
    /// </summary>
    public string LocalEntregaEmpresa => $"{NrCnpjEmpresa} - {NmEmpresa}";

    public string LocalEntregaEndereco => string.Join(" - ", new[]
    {
        DsEnderecoEmpresa,
        NmCidadeEmpresa,
        SgUfEmpresa,
        string.IsNullOrWhiteSpace(NrCepEmpresa) ? null : $"CEP: {NrCepEmpresa}"
    }.Where(parte => !string.IsNullOrWhiteSpace(parte)));

    /// <summary>
    /// O fornecedor so pode responder enquanto a cotacao esta em andamento e ele nao declinou.
    /// </summary>
    public bool PermiteResposta =>
        CdSituacao == SituacaoCotacao.EmAndamento &&
        CdSituacaoParticipacao != SituacaoParticipacao.Declinada;
}
