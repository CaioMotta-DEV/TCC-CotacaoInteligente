using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PortalCompras.Enums;

namespace PortalCompras.Dados.Entidades;

[Table("tb_cotacao")]
public class Cotacao
{
    [Key]
    [Column("id_cotacao")]
    public int IdCotacao { get; set; }

    [Column("id_empresa")]
    public int IdEmpresa { get; set; }

    [Column("nr_cotacao")]
    public int NrCotacao { get; set; }

    [Column("nr_ano")]
    public int NrAno { get; set; }

    [Column("ds_cotacao")]
    public string DsCotacao { get; set; } = string.Empty;

    [Column("nm_comprador")]
    public string? NmComprador { get; set; }

    [Column("ds_observacao")]
    public string? DsObservacao { get; set; }

    [Column("dt_abertura")]
    public DateTime DtAbertura { get; set; }

    [Column("dt_encerramento")]
    public DateTime DtEncerramento { get; set; }

    [Column("cd_situacao")]
    public SituacaoCotacao CdSituacao { get; set; } = SituacaoCotacao.EmAndamento;

    [Column("dt_cadastro")]
    public DateTime DtCadastro { get; set; } = DateTime.Now;

    [ForeignKey(nameof(CotacaoItem.IdCotacao))]
    public List<CotacaoItem> Itens { get; set; } = [];

    [ForeignKey(nameof(CotacaoFornecedor.IdCotacao))]
    public List<CotacaoFornecedor> Fornecedores { get; set; } = [];
}
