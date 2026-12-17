namespace PortalCompras.Modelos;

/// <summary>
/// Anexo listado na janela de anexos (consultas Anexo.ListarAnexosItem / ListarAnexosProposta).
/// O conteudo do arquivo nao e carregado na lista; o download busca pelo id.
/// </summary>
public class AnexoModelo
{
    public int IdAnexo { get; set; }
    public string NmArquivo { get; set; } = string.Empty;
    public string DsTipoConteudo { get; set; } = string.Empty;
    public int QtBytes { get; set; }
    public DateTime DtCadastro { get; set; }

    public string Tamanho => QtBytes switch
    {
        < 1024 => $"{QtBytes} B",
        < 1024 * 1024 => $"{QtBytes / 1024d:N1} KB",
        _ => $"{QtBytes / (1024d * 1024):N1} MB"
    };
}
