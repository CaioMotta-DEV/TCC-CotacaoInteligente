namespace PortalCompras.Modelos;

/// <summary>
/// Orcamento do fornecedor selecionado na janela do Preenchimento inteligente (PDF ou Excel).
/// </summary>
public class ArquivoOrcamento
{
    public string NmArquivo { get; set; } = string.Empty;
    public string DsTipo { get; set; } = string.Empty;
    public byte[] Conteudo { get; set; } = [];

    public bool EhPdf => Path.GetExtension(NmArquivo).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
    public bool EhExcel => Path.GetExtension(NmArquivo).Equals(".xlsx", StringComparison.OrdinalIgnoreCase);

    public string Tamanho => Conteudo.Length < 1024 * 1024
        ? $"{Conteudo.Length / 1024d:N1} KB"
        : $"{Conteudo.Length / (1024d * 1024):N1} MB";
}
