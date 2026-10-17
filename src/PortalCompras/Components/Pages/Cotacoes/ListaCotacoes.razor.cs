using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Servicos;
using PortalCompras.Utilitarios;

namespace PortalCompras.Components.Pages.Cotacoes;

/// <summary>
/// Tela principal: grid de cotacoes da empresa logada.
/// </summary>
public partial class ListaCotacoes
{
    [Inject] private CotacaoServico CotacaoServico { get; set; } = default!;
    [Inject] private SessaoPortal Sessao { get; set; } = default!;
    [Inject] private IToastNotificationService Notificacao { get; set; } = default!;
    [Inject] private IDialogService Dialogo { get; set; } = default!;

    private readonly FiltroCotacao _filtro = new();
    private readonly List<OpcaoEnum<SituacaoCotacao>> _situacoes = EnumExtensoes.ListarOpcoes<SituacaoCotacao>();
    private readonly int[] _tamanhosPagina = [10, 20, 50];

    private List<CotacaoResumo> _cotacoes = [];
    private CotacaoJanela _janela = default!;
    private string? _erroCarregamento;

    protected override async Task OnInitializedAsync()
    {
        // Voltou para a tela da empresa: encerra a representacao de fornecedor, se houver
        Sessao.EncerrarRepresentacao();
        await PesquisarAsync();
    }

    private async Task PesquisarAsync()
    {
        try
        {
            _erroCarregamento = null;
            _cotacoes = await CotacaoServico.ListarCotacoesAsync(_filtro);
        }
        catch (Exception ex)
        {
            _erroCarregamento = NotificacaoExtensoes.MensagemErro(ex);
        }
    }

    private async Task LimparFiltrosAsync()
    {
        _filtro.Pesquisa = null;
        _filtro.Situacao = null;
        _filtro.DataInicial = null;
        _filtro.DataFinal = null;

        await PesquisarAsync();
    }

    private Task AbrirNovaCotacaoAsync() => _janela.AbrirAsync(ModoJanela.Novo);

    private Task AbrirCotacaoAsync(ModoJanela modo, int idCotacao) => _janela.AbrirAsync(modo, idCotacao);

    private Task AoClicarDuasVezesAsync(GridRowClickEventArgs argumentos)
    {
        var cotacao = (CotacaoResumo)argumentos.Grid.GetDataItem(argumentos.VisibleIndex);
        return AbrirCotacaoAsync(ModoJanela.Visualizar, cotacao.IdCotacao);
    }

    private async Task ExcluirCotacaoAsync(CotacaoResumo cotacao)
    {
        var confirmou = await Dialogo.ConfirmAsync(new MessageBoxOptions
        {
            Title = "Excluir cotação",
            Text = string.Format(Mensagens.ConfirmarExclusaoCotacao, cotacao.NumeroFormatado),
            OkButtonText = "Excluir",
            CancelButtonText = "Cancelar",
            RenderStyle = MessageBoxRenderStyle.Danger
        });

        if (!confirmou)
            return;

        try
        {
            await CotacaoServico.ExcluirCotacaoAsync(cotacao.IdCotacao);
            Notificacao.Sucesso(string.Format(Mensagens.CotacaoExcluida, cotacao.NumeroFormatado));
            await PesquisarAsync();
        }
        catch (Exception ex)
        {
            Notificacao.Erro(ex);
        }
    }

    private async Task AoSalvarCotacaoAsync(string mensagem)
    {
        Notificacao.Sucesso(mensagem);
        await PesquisarAsync();
    }
}
