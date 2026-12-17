using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using PortalCompras.Components.Shared;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Servicos;
using PortalCompras.Utilitarios;

namespace PortalCompras.Components.Pages.Cotacoes;

/// <summary>
/// Janela de cotacao. Os itens e fornecedores ficam em memoria ate o usuario salvar.
/// </summary>
public partial class CotacaoJanela
{
    [Inject] private CotacaoServico CotacaoServico { get; set; } = default!;
    [Inject] private CadastroServico CadastroServico { get; set; } = default!;
    [Inject] private IToastNotificationService Notificacao { get; set; } = default!;
    [Inject] private NavigationManager Navegacao { get; set; } = default!;

    /// <summary>
    /// Disparado apos salvar, com a mensagem de sucesso.
    /// </summary>
    [Parameter] public EventCallback<string> Salvo { get; set; }

    private bool _visivel;
    private bool _salvando;
    private int _abaAtiva;
    private ModoJanela _modo;
    private CotacaoFormulario _modelo = new();
    private List<string> _erros = [];

    // Listas dos combos (carregadas na primeira abertura)
    private List<ProdutoOpcao> _produtos = [];
    private List<UnidadeOpcao> _unidades = [];
    private List<FornecedorOpcao> _fornecedores = [];

    // Painel de inclusao/edicao de item
    private CotacaoItemModelo? _itemEmEdicao;
    private int? _itemIdProduto;
    private int? _itemIdUnidade;
    private decimal _itemQuantidade = 1;
    private decimal? _itemValorPrevisto;
    private string? _itemAplicacao;
    private List<string> _errosItem = [];

    // Painel de inclusao de fornecedor
    private int? _idFornecedorSelecionado;
    private List<string> _errosFornecedor = [];

    // Anexos do item (gravados na hora, independentes do botao Salvar)
    private AnexosJanela _janelaAnexos = default!;
    private CotacaoItemModelo? _itemDosAnexos;

    private bool SomenteLeitura => _modo == ModoJanela.Visualizar;

    private string Titulo => _modo switch
    {
        ModoJanela.Novo => "Nova cotação",
        ModoJanela.Editar => $"Editar cotação {_modelo.NumeroFormatado} - {_modelo.DsCotacao}",
        _ => $"Cotação {_modelo.NumeroFormatado} - {_modelo.DsCotacao}"
    };

    /// <summary>
    /// Abre a janela no modo informado. Para editar/visualizar, informe o id da cotacao.
    /// </summary>
    public async Task AbrirAsync(ModoJanela modo, int? idCotacao = null)
    {
        try
        {
            await CarregarListasAsync();

            CotacaoFormulario? modelo = modo == ModoJanela.Novo
                ? CotacaoServico.CriarNovaCotacao()
                : await CotacaoServico.ObterCotacaoAsync(idCotacao!.Value);

            if (modelo is null)
            {
                Notificacao.Erro(new InvalidOperationException(Mensagens.CotacaoNaoEncontrada));
                return;
            }

            _modo = modo;
            _modelo = modelo;
            _erros = [];
            _errosFornecedor = [];
            _idFornecedorSelecionado = null;
            _abaAtiva = 0;
            LimparItem();

            _visivel = true;
            StateHasChanged();
        }
        catch (Exception ex)
        {
            Notificacao.Erro(ex);
        }
    }

    private async Task CarregarListasAsync()
    {
        if (_produtos.Count == 0)
            _produtos = await CadastroServico.ListarProdutosAsync();

        if (_unidades.Count == 0)
            _unidades = await CadastroServico.ListarUnidadesMedidaAsync();

        if (_fornecedores.Count == 0)
            _fornecedores = await CadastroServico.ListarFornecedoresAsync();
    }

    private void PassarParaEdicao()
    {
        _modo = ModoJanela.Editar;
        LimparItem();
    }

    private void Fechar() => _visivel = false;

    private async Task SalvarAsync()
    {
        _erros = CotacaoServico.ValidarCotacao(_modelo);
        if (_erros.Count > 0)
            return;

        _salvando = true;
        try
        {
            var numero = await CotacaoServico.SalvarCotacaoAsync(_modelo);
            var mensagem = _modo == ModoJanela.Novo ? Mensagens.CotacaoCriada : Mensagens.CotacaoAtualizada;

            _visivel = false;
            await Salvo.InvokeAsync(string.Format(mensagem, numero));
        }
        catch (Exception ex)
        {
            _erros = [NotificacaoExtensoes.MensagemErro(ex)];
        }
        finally
        {
            _salvando = false;
        }
    }

    // ---------- Itens ----------

    private void AoSelecionarProduto(int? idProduto)
    {
        _itemIdProduto = idProduto;

        // Sugere a unidade padrao do produto
        var produto = _produtos.FirstOrDefault(p => p.IdProduto == idProduto);
        if (produto is not null)
            _itemIdUnidade = produto.IdUnidadeMedida;
    }

    private void SalvarItem()
    {
        _errosItem = [];

        if (_itemIdProduto is null)
            _errosItem.Add(Mensagens.ProdutoObrigatorio);

        if (_itemIdUnidade is null)
            _errosItem.Add(Mensagens.UnidadeObrigatoria);

        if (_itemQuantidade <= 0)
            _errosItem.Add(Mensagens.QuantidadeInvalida);

        if (_errosItem.Count > 0)
            return;

        var produto = _produtos.First(p => p.IdProduto == _itemIdProduto);
        var unidade = _unidades.First(u => u.IdUnidadeMedida == _itemIdUnidade);

        var item = _itemEmEdicao ?? new CotacaoItemModelo();
        item.IdProduto = produto.IdProduto;
        item.NrCodigoInterno = produto.NrCodigoInterno;
        item.DsProduto = produto.DsProduto;
        item.IdUnidadeMedida = unidade.IdUnidadeMedida;
        item.SgUnidade = unidade.SgUnidade;
        item.QtSolicitada = _itemQuantidade;
        item.VlPrevisto = _itemValorPrevisto;
        item.DsAplicacao = _itemAplicacao;

        if (_itemEmEdicao is null)
            _modelo.Itens.Add(item);

        RenumerarItens();
        LimparItem();
    }

    private void EditarItem(CotacaoItemModelo item)
    {
        _itemEmEdicao = item;
        _itemIdProduto = item.IdProduto;
        _itemIdUnidade = item.IdUnidadeMedida;
        _itemQuantidade = item.QtSolicitada;
        _itemValorPrevisto = item.VlPrevisto;
        _itemAplicacao = item.DsAplicacao;
        _errosItem = [];
    }

    private void RemoverItem(CotacaoItemModelo item)
    {
        _modelo.Itens.Remove(item);

        if (_itemEmEdicao == item)
            LimparItem();

        RenumerarItens();
    }

    private void LimparItem()
    {
        _itemEmEdicao = null;
        _itemIdProduto = null;
        _itemIdUnidade = null;
        _itemQuantidade = 1;
        _itemValorPrevisto = null;
        _itemAplicacao = null;
        _errosItem = [];
    }

    /// <summary>
    /// Mantem a sequencia 1, 2, 3... e troca a instancia da lista para a grid atualizar.
    /// </summary>
    private void RenumerarItens()
    {
        for (var indice = 0; indice < _modelo.Itens.Count; indice++)
            _modelo.Itens[indice].NrSequencia = indice + 1;

        _modelo.Itens = [.. _modelo.Itens];
    }

    // ---------- Anexos do item ----------

    private async Task AbrirAnexosAsync(CotacaoItemModelo item)
    {
        _itemDosAnexos = item;
        await _janelaAnexos.AbrirAsync(TipoAnexo.ItemCotacao, item.IdCotacaoItem!.Value, null,
            $"Anexos do item {item.NrSequencia} - {item.DsProduto}", SomenteLeitura);
    }

    private void AoAlterarAnexos(int quantidade)
    {
        if (_itemDosAnexos is null)
            return;

        _itemDosAnexos.QtAnexos = quantidade;
        _modelo.Itens = [.. _modelo.Itens];
    }

    // ---------- Fornecedores ----------

    private void AdicionarFornecedor()
    {
        _errosFornecedor = [];

        var fornecedor = _fornecedores.FirstOrDefault(f => f.IdFornecedor == _idFornecedorSelecionado);
        if (fornecedor is null)
        {
            _errosFornecedor.Add(Mensagens.FornecedorNaoSelecionado);
            return;
        }

        if (_modelo.Fornecedores.Any(f => f.IdFornecedor == fornecedor.IdFornecedor))
        {
            _errosFornecedor.Add(Mensagens.FornecedorJaAdicionado);
            return;
        }

        _modelo.Fornecedores = [.. _modelo.Fornecedores, new CotacaoFornecedorModelo
        {
            IdFornecedor = fornecedor.IdFornecedor,
            NmRazaoSocial = fornecedor.NmRazaoSocial,
            NrCnpj = fornecedor.NrCnpj,
            DsEmail = fornecedor.DsEmail
        }];

        _idFornecedorSelecionado = null;
    }

    private void RemoverFornecedor(CotacaoFornecedorModelo fornecedor) =>
        _modelo.Fornecedores = _modelo.Fornecedores.Where(f => f != fornecedor).ToList();

    private void Representar(CotacaoFornecedorModelo fornecedor)
    {
        _visivel = false;
        Navegacao.NavigateTo($"/fornecedor/cotacao/{fornecedor.IdCotacaoFornecedor}");
    }
}
