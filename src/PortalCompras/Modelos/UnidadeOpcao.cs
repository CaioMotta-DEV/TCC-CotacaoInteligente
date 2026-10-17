namespace PortalCompras.Modelos;

/// <summary>
/// Unidade de medida exibida no combo de itens (consulta Cadastro.ListarUnidadesMedida).
/// </summary>
public class UnidadeOpcao
{
    public int IdUnidadeMedida { get; set; }
    public string SgUnidade { get; set; } = string.Empty;
    public string DsUnidade { get; set; } = string.Empty;

    public string Texto => $"{SgUnidade} - {DsUnidade}";
}
