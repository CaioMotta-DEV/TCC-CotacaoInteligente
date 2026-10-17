using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_cotacao_item")]
public class CotacaoItem
{
    [Key]
    [Column("id_cotacao_item")]
    public int IdCotacaoItem { get; set; }

    [Column("id_cotacao")]
    public int IdCotacao { get; set; }

    [Column("nr_sequencia")]
    public int NrSequencia { get; set; }

    [Column("id_produto")]
    public int IdProduto { get; set; }

    [Column("id_unidade_medida")]
    public int IdUnidadeMedida { get; set; }

    [Column("qt_solicitada")]
    public decimal QtSolicitada { get; set; }

    [Column("vl_previsto")]
    public decimal? VlPrevisto { get; set; }

    [Column("ds_aplicacao")]
    public string? DsAplicacao { get; set; }

    [Column("ds_observacao")]
    public string? DsObservacao { get; set; }
}
