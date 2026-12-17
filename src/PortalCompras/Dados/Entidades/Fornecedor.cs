using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalCompras.Dados.Entidades;

[Table("tb_fornecedor")]
public class Fornecedor
{
    [Key]
    [Column("id_fornecedor")]
    public int IdFornecedor { get; set; }

    [Column("nm_razao_social")]
    public string NmRazaoSocial { get; set; } = string.Empty;

    [Column("nm_fantasia")]
    public string NmFantasia { get; set; } = string.Empty;

    [Column("nr_cnpj")]
    public string NrCnpj { get; set; } = string.Empty;

    [Column("ds_email")]
    public string? DsEmail { get; set; }

    [Column("nr_telefone")]
    public string? NrTelefone { get; set; }

    [Column("nm_contato")]
    public string? NmContato { get; set; }

    [Column("ds_endereco")]
    public string? DsEndereco { get; set; }

    [Column("nm_cidade")]
    public string? NmCidade { get; set; }

    [Column("sg_uf")]
    public string? SgUf { get; set; }

    [Column("nr_cep")]
    public string? NrCep { get; set; }

    [Column("fl_ativo")]
    public bool FlAtivo { get; set; } = true;

    [Column("dt_cadastro")]
    public DateTime DtCadastro { get; set; } = DateTime.Now;
}
