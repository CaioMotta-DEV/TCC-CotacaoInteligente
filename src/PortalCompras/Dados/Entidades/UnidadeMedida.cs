using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_unidade_medida")]
public class UnidadeMedida
{
    [Key]
    [Column("id_unidade_medida")]
    public int IdUnidadeMedida { get; set; }

    [Column("sg_unidade")]
    public string SgUnidade { get; set; } = string.Empty;

    [Column("ds_unidade")]
    public string DsUnidade { get; set; } = string.Empty;

    [Column("fl_ativo")]
    public bool FlAtivo { get; set; } = true;
}
