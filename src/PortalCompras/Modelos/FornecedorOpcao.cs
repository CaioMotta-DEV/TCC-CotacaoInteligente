namespace PortalCompras.Modelos;

/// <summary>
/// Fornecedor exibido no combo da cotacao (consulta Cadastro.ListarFornecedores).
/// </summary>
public class FornecedorOpcao
{
    public int IdFornecedor { get; set; }
    public string NmRazaoSocial { get; set; } = string.Empty;
    public string NmFantasia { get; set; } = string.Empty;
    public string NrCnpj { get; set; } = string.Empty;
    public string? DsEmail { get; set; }

    public string Texto => $"{NmRazaoSocial} ({NrCnpj})";
}
