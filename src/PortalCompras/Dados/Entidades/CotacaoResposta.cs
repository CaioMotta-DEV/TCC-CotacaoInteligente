using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PortalCompras.Enums;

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

    [Column("id_unidade_medida")]
    public int? IdUnidadeMedida { get; set; }

    [Column("qt_ofertada")]
    public decimal? QtOfertada { get; set; }

    [Column("id_moeda")]
    public int? IdMoeda { get; set; }

    [Column("vl_unitario")]
    public decimal? VlUnitario { get; set; }

    [Column("cd_origem_material")]
    public OrigemMaterial? CdOrigemMaterial { get; set; }

    [Column("nr_ncm")]
    public string? NrNcm { get; set; }

    [Column("ds_marca")]
    public string? DsMarca { get; set; }

    [Column("ds_modelo")]
    public string? DsModelo { get; set; }

    [Column("qt_prazo_entrega")]
    public int? QtPrazoEntrega { get; set; }

    [Column("id_condicao_pagamento")]
    public int? IdCondicaoPagamento { get; set; }

    [Column("cd_tipo_frete")]
    public TipoFrete? CdTipoFrete { get; set; }

    [Column("vl_frete")]
    public decimal? VlFrete { get; set; }

    [Column("vl_seguro")]
    public decimal? VlSeguro { get; set; }

    [Column("cd_tipo_desconto")]
    public TipoDesconto? CdTipoDesconto { get; set; }

    [Column("vl_desconto")]
    public decimal? VlDesconto { get; set; }

    [Column("fl_icms_st")]
    public bool FlIcmsSt { get; set; }

    [Column("pc_base_icms")]
    public decimal? PcBaseIcms { get; set; }

    [Column("pc_icms")]
    public decimal? PcIcms { get; set; }

    [Column("cd_modo_icms")]
    public ModoImposto? CdModoIcms { get; set; }

    [Column("pc_pis")]
    public decimal? PcPis { get; set; }

    [Column("cd_modo_pis")]
    public ModoImposto? CdModoPis { get; set; }

    [Column("pc_cofins")]
    public decimal? PcCofins { get; set; }

    [Column("cd_modo_cofins")]
    public ModoImposto? CdModoCofins { get; set; }

    [Column("pc_ipi")]
    public decimal? PcIpi { get; set; }

    [Column("cd_modo_ipi")]
    public ModoImposto? CdModoIpi { get; set; }

    [Column("ds_observacao")]
    public string? DsObservacao { get; set; }

    [Column("fl_declinado")]
    public bool FlDeclinado { get; set; }

    [Column("dt_resposta")]
    public DateTime DtResposta { get; set; } = DateTime.Now;
}
