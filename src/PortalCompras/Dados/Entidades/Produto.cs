using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_produto")]
public class Produto
{
    [Key]
    [Column("id_produto")]
    public int IdProduto { get; set; }

    [Column("nr_codigo_interno")]
    public string NrCodigoInterno { get; set; } = string.Empty;

    [Column("ds_produto")]
    public string DsProduto { get; set; } = string.Empty;

    [Column("id_unidade_medida")]
    public int IdUnidadeMedida { get; set; }

    [Column("nr_ncm")]
    public string? NrNcm { get; set; }

    [Column("fl_ativo")]
    public bool FlAtivo { get; set; } = true;
}
