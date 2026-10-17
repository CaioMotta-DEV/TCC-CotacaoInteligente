using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_cotacao_resposta")]
public class CotacaoResposta
{
    [Key]
    [Column("id_cotacao_resposta")]
    public int IdCotacaoResposta { get; set; }

    [Column("id_cotacao_fornecedor")]
    public int IdCotacaoFornecedor { get; set; }

    [Column("id_cotacao_item")]
    public int IdCotacaoItem { get; set; }

    [Column("vl_unitario")]
    public decimal? VlUnitario { get; set; }

    [Column("ds_marca")]
    public string? DsMarca { get; set; }

    [Column("ds_modelo")]
    public string? DsModelo { get; set; }

    [Column("qt_prazo_entrega")]
    public int? QtPrazoEntrega { get; set; }

    [Column("id_condicao_pagamento")]
    public int? IdCondicaoPagamento { get; set; }

    [Column("vl_frete")]
    public decimal? VlFrete { get; set; }

    [Column("pc_icms")]
    public decimal? PcIcms { get; set; }

    [Column("pc_ipi")]
    public decimal? PcIpi { get; set; }

    [Column("ds_observacao")]
    public string? DsObservacao { get; set; }

    [Column("fl_declinado")]
    public bool FlDeclinado { get; set; }

    [Column("dt_resposta")]
    public DateTime DtResposta { get; set; } = DateTime.Now;
}
