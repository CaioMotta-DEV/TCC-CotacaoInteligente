using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;
using PortalCompras.Modelos;

namespace PortalCompras.Servicos;

/// <summary>
/// Consultas de apoio: empresa logada e listas usadas nos combos.
/// </summary>
public class CadastroServico : ServicoBase
{
    public CadastroServico(IDbContextFactory<ContextoPortal> fabricaContexto, GerenciadorConsultas consultas)
        : base(fabricaContexto, consultas)
    {
    }

    protected override string Modulo => "Cadastro";

    public Task<EmpresaLogada?> ObterEmpresaAsync(int idEmpresa) =>
        ConsultarPrimeiroAsync<EmpresaLogada>("ObterEmpresa",
            Parametro("id_empresa", idEmpresa, NpgsqlDbType.Integer));

    public Task<List<ProdutoOpcao>> ListarProdutosAsync() =>
        ConsultarAsync<ProdutoOpcao>("ListarProdutos");

    public Task<List<UnidadeOpcao>> ListarUnidadesMedidaAsync() =>
        ConsultarAsync<UnidadeOpcao>("ListarUnidadesMedida");

    public Task<List<FornecedorOpcao>> ListarFornecedoresAsync() =>
        ConsultarAsync<FornecedorOpcao>("ListarFornecedores");

    public Task<List<OpcaoCombo>> ListarCondicoesPagamentoAsync() =>
        ConsultarAsync<OpcaoCombo>("ListarCondicoesPagamento");

    public Task<List<OpcaoCombo>> ListarMoedasAsync() =>
        ConsultarAsync<OpcaoCombo>("ListarMoedas");
}
