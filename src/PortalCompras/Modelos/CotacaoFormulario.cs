using System.ComponentModel.DataAnnotations.Schema;
using PortalCompras.Enums;
using PortalCompras.Utilitarios;

namespace PortalCompras.Modelos;

/// <summary>
/// Dados da janela de cotacao (novo, editar e visualizar).
/// O cabecalho vem da consulta Cotacao.ObterCotacao; itens e fornecedores de consultas proprias.
/// </summary>
public class CotacaoFormulario
{
    public int IdCotacao { get; set; }
    public int NrCotacao { get; set; }
    public int NrAno { get; set; }
    public string DsCotacao { get; set; } = string.Empty;
    public string? NmComprador { get; set; }
    public string? DsObservacao { get; set; }
    public DateTime DtAbertura { get; set; }
    public DateTime DtEncerramento { get; set; }
    public SituacaoCotacao CdSituacao { get; set; } = SituacaoCotacao.EmAndamento;

    [NotMapped]
    public List<CotacaoItemModelo> Itens { get; set; } = [];

    [NotMapped]
    public List<CotacaoFornecedorModelo> Fornecedores { get; set; } = [];

    public bool EhNova => IdCotacao == 0;

    public string NumeroFormatado => EhNova ? "Nova" : Formatacao.NumeroCotacao(NrCotacao, NrAno);
}
