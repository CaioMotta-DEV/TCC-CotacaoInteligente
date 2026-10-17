using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_condicao_pagamento")]
public class CondicaoPagamento
{
    [Key]
    [Column("id_condicao_pagamento")]
    public int IdCondicaoPagamento { get; set; }

    [Column("ds_condicao")]
    public string DsCondicao { get; set; } = string.Empty;

    [Column("qt_dias")]
    public int QtDias { get; set; }

    [Column("fl_ativo")]
    public bool FlAtivo { get; set; } = true;
}
