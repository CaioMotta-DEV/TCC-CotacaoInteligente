namespace PortalCompras.Servicos;

/// <summary>
/// Simula o usuario logado no portal (sem login real).
/// Guarda a empresa logada e, quando houver, o fornecedor que esta sendo representado.
/// Um objeto por circuito (aba do navegador).
/// </summary>
public class SessaoPortal
{
    public SessaoPortal(IConfiguration configuracao)
    {
        IdEmpresa = configuracao.GetValue("Portal:IdEmpresaLogada", 1);
    }

    public int IdEmpresa { get; }
    public string NomeEmpresa { get; private set; } = string.Empty;

    public int? IdFornecedorRepresentado { get; private set; }
    public string? NomeFornecedorRepresentado { get; private set; }

    public bool EstaRepresentando => IdFornecedorRepresentado.HasValue;

    /// <summary>
    /// Avisa o layout para atualizar o cabecalho.
    /// </summary>
    public event Action? SessaoAlterada;

    public void DefinirNomeEmpresa(string nome)
    {
        NomeEmpresa = nome;
        SessaoAlterada?.Invoke();
    }

    public void RepresentarFornecedor(int idFornecedor, string nome)
    {
        IdFornecedorRepresentado = idFornecedor;
        NomeFornecedorRepresentado = nome;
        SessaoAlterada?.Invoke();
    }

    public void EncerrarRepresentacao()
    {
        if (!EstaRepresentando)
            return;

        IdFornecedorRepresentado = null;
        NomeFornecedorRepresentado = null;
        SessaoAlterada?.Invoke();
    }
}
