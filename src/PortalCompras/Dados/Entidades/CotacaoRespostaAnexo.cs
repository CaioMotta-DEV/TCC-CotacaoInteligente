using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_cotacao_resposta_anexo")]
public class CotacaoRespostaAnexo
{
    [Key]
    [Column("id_cotacao_resposta_anexo")]
    public int IdCotacaoRespostaAnexo { get; set; }

    [Column("id_cotacao_fornecedor")]
    public int IdCotacaoFornecedor { get; set; }

    [Column("id_cotacao_item")]
    public int IdCotacaoItem { get; set; }

    [Column("nm_arquivo")]
    public string NmArquivo { get; set; } = string.Empty;

    [Column("ds_tipo_conteudo")]
    public string DsTipoConteudo { get; set; } = string.Empty;

    [Column("qt_bytes")]
    public int QtBytes { get; set; }

    [Column("bl_conteudo")]
    public byte[] BlConteudo { get; set; } = [];

    [Column("dt_cadastro")]
    public DateTime DtCadastro { get; set; } = DateTime.Now;
}
