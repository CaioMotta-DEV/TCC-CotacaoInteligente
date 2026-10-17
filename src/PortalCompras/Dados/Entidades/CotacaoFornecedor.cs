using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PortalCompras.Enums;

namespace PortalCompras.Dados.Entidades;

[Table("tb_cotacao_fornecedor")]
public class CotacaoFornecedor
{
    [Key]
    [Column("id_cotacao_fornecedor")]
    public int IdCotacaoFornecedor { get; set; }

    [Column("id_cotacao")]
    public int IdCotacao { get; set; }

    [Column("id_fornecedor")]
    public int IdFornecedor { get; set; }

    [Column("cd_situacao_participacao")]
    public SituacaoParticipacao CdSituacaoParticipacao { get; set; } = SituacaoParticipacao.Pendente;

    [Column("dt_envio")]
    public DateTime DtEnvio { get; set; } = DateTime.Now;

    [Column("dt_resposta")]
    public DateTime? DtResposta { get; set; }
}
