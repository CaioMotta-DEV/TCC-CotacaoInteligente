namespace PortalCompras.Modelos;

/// <summary>
/// Produto exibido no combo de itens da cotacao (consulta Cadastro.ListarProdutos).
/// </summary>
public class ProdutoOpcao
{
    public int IdProduto { get; set; }
    public string NrCodigoInterno { get; set; } = string.Empty;
    public string DsProduto { get; set; } = string.Empty;
    public int IdUnidadeMedida { get; set; }

    public string Texto => $"{NrCodigoInterno} - {DsProduto}";
}
