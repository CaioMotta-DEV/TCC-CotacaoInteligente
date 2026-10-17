namespace PortalCompras.Modelos;

/// <summary>
/// Empresa exibida no cabecalho do portal (consulta Cadastro.ObterEmpresa).
/// </summary>
public class EmpresaLogada
{
    public int IdEmpresa { get; set; }
    public string NmRazaoSocial { get; set; } = string.Empty;
    public string NmFantasia { get; set; } = string.Empty;
    public string NrCnpj { get; set; } = string.Empty;
}
