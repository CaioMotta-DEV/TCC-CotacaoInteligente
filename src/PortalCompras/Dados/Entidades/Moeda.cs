using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_moeda")]
public class Moeda
{
    [Key]
    [Column("id_moeda")]
    public int IdMoeda { get; set; }

    [Column("sg_moeda")]
    public string SgMoeda { get; set; } = string.Empty;

    [Column("ds_moeda")]
    public string DsMoeda { get; set; } = string.Empty;

    [Column("fl_ativo")]
    public bool FlAtivo { get; set; } = true;
}
