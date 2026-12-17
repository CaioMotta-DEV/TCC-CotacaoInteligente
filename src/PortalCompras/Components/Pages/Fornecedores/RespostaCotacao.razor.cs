using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Servicos;
using PortalCompras.Utilitarios;

namespace PortalCompras.Components.Pages.Fornecedores;

/// <summary>
/// Tela do fornecedor representado: lista os itens da cotacao para resposta.
/// </summary>
public partial class RespostaCotacao
{
    private const int ItensPorPagina = 5;

    [Inject] private RespostaServico RespostaServico { get; set; } = default!;
    [Inject] private CadastroServico CadastroServico { get; set; } = default!;
    [Inject] private SessaoPortal Sessao { get; set; } = default!;
    [Inject] private IToastNotificationService Notificacao { get; set; } = default!;
    [Inject] private IDialogService Dialogo { get; set; } = default!;
    [Inject] private NavigationManager Navegacao { get; set; } = default!;

    [Parameter] public int IdCotacaoFornecedor { get; set; }

    private ParticipacaoCotacao? _participacao;
    private List<RespostaItemModelo> _itens = [];
    private List<OpcaoCombo> _condicoes = [];
    private List<OpcaoCombo> _moedas = [];
    private List<UnidadeOpcao> _unidades = [];
    private RespostaJanela _janela = default!;
    private PreenchimentoInteligenteJanela _janelaPreenchimento = default!;
    private string? _erroCarregamento;
    private bool _ajudaVisivel;
    private int _paginaAtual;

    private int TotalPaginas => Math.Max(1, (int)Math.Ceiling(_itens.Count / (double)ItensPorPagina));

    private IEnumerable<RespostaItemModelo> ItensDaPagina =>
        _itens.Skip(_paginaAtual * ItensPorPagina).Take(ItensPorPagina);

    /// <summary>
    /// Itens que ainda aceitam resposta: tudo menos os declinados.
    /// </summary>
    private List<RespostaItemModelo> ItensRespondiveis =>
        _itens.Where(i => i.Situacao != SituacaoRespostaItem.Declinado).ToList();

    protected override async Task OnParametersSetAsync()
    {
        _paginaAtual = 0;
        await CarregarAsync();
    }

    private async Task CarregarAsync()
    {
        try
        {
            _erroCarregamento = null;
            _participacao = await RespostaServico.ObterParticipacaoAsync(IdCotacaoFornecedor);

            if (_participacao is null)
            {
                _erroCarregamento = Mensagens.ParticipacaoNaoEncontrada;
                return;
            }

            Sessao.RepresentarFornecedor(_participacao.IdFornecedor, _participacao.NmFornecedor);
            _itens = await RespostaServico.ListarItensAsync(IdCotacaoFornecedor);

            if (_condicoes.Count == 0)
                _condicoes = await CadastroServico.ListarCondicoesPagamentoAsync();

            if (_moedas.Count == 0)
                _moedas = await CadastroServico.ListarMoedasAsync();

            if (_unidades.Count == 0)
                _unidades = await CadastroServico.ListarUnidadesMedidaAsync();

            // Garante uma pagina valida depois de recarregar
            _paginaAtual = Math.Min(_paginaAtual, TotalPaginas - 1);
        }
        catch (Exception ex)
        {
            _erroCarregamento = NotificacaoExtensoes.MensagemErro(ex);
        }
    }

    // ---------- Textos e estilos ----------

    private string TextoStatus
    {
        get
        {
            if (_participacao!.CdSituacaoParticipacao == SituacaoParticipacao.Declinada)
                return Mensagens.ParticipacaoDeclinada;

            if (_participacao.CdSituacao == SituacaoCotacao.EmAnalise)
                return Mensagens.CotacaoEmAnalise;

            var respondidos = _itens.Count(i => i.Situacao == SituacaoRespostaItem.Respondido);
            var declinados = _itens.Count(i => i.Situacao == SituacaoRespostaItem.Declinado);

            if (respondidos + declinados == 0)
                return Mensagens.NenhumItemRespondido;

            if (respondidos + declinados == _itens.Count)
                return Mensagens.TodosItensRespondidos;

            return string.Format(Mensagens.ResumoRespostas, respondidos, _itens.Count, declinados);
        }
    }

    private string ClasseStatus =>
        _participacao!.CdSituacaoParticipacao == SituacaoParticipacao.Declinada ? "alerta-erro"
        : _participacao.CdSituacao == SituacaoCotacao.EmAnalise ? "alerta-info"
        : _itens.All(i => i.Situacao != SituacaoRespostaItem.Pendente) ? "alerta-sucesso"
        : "alerta-aviso";

    private static string ClasseItem(RespostaItemModelo item) => item.Situacao switch
    {
        SituacaoRespostaItem.Respondido => "item-respondido",
        SituacaoRespostaItem.Declinado => "item-declinado",
        _ => string.Empty
    };

    private string DescricaoCondicao(int? idCondicao) =>
        _condicoes.FirstOrDefault(c => c.Id == idCondicao)?.Descricao ?? "-";

    private string DescricaoMoeda(int? idMoeda) =>
        _moedas.FirstOrDefault(m => m.Id == idMoeda)?.Descricao.Split(" - ")[0] ?? string.Empty;

    // ---------- Acoes ----------

    private void AlternarAjuda() => _ajudaVisivel = !_ajudaVisivel;

    private void AbrirPreenchimentoInteligente() => _janelaPreenchimento.Abrir();

    /// <summary>
    /// Mantem a contagem de anexos da tela alinhada com a janela (os anexos sao gravados na hora).
    /// </summary>
    private void AoAlterarAnexosProposta((int IdCotacaoItem, int Quantidade) alteracao)
    {
        var item = _itens.FirstOrDefault(i => i.IdCotacaoItem == alteracao.IdCotacaoItem);
        if (item is not null)
            item.QtAnexosProposta = alteracao.Quantidade;
    }

    private void ResponderItem(RespostaItemModelo item) => _janela.Abrir([item], respostaEmLote: false);

    private void ResponderTodas() => _janela.Abrir(ItensRespondiveis, respostaEmLote: true);

    /// <summary>
    /// O Preenchimento inteligente nao grava nada: abre a resposta em lote ja preenchida para revisao.
    /// </summary>
    private void AoPreencher(ResultadoPreenchimento resultado) =>
        _janela.Abrir(resultado.Itens, respostaEmLote: true, resultado);

    private async Task AoSalvarRespostasAsync(int quantidade)
    {
        Notificacao.Sucesso(string.Format(Mensagens.RespostasSalvas, quantidade));
        await CarregarAsync();
    }

    private async Task DeclinarItemAsync(RespostaItemModelo item)
    {
        try
        {
            await RespostaServico.DeclinarItemAsync(IdCotacaoFornecedor, item.IdCotacaoItem);
            Notificacao.Sucesso(string.Format(Mensagens.ItemDeclinado, item.NrSequencia));
            await CarregarAsync();
        }
        catch (Exception ex)
        {
            Notificacao.Erro(ex);
        }
    }

    private async Task ReabrirItemAsync(RespostaItemModelo item)
    {
        try
        {
            await RespostaServico.ReabrirItemAsync(IdCotacaoFornecedor, item.IdCotacaoItem);
            Notificacao.Sucesso(string.Format(Mensagens.ItemReaberto, item.NrSequencia));
            await CarregarAsync();
        }
        catch (Exception ex)
        {
            Notificacao.Erro(ex);
        }
    }

    private async Task NaoParticiparAsync()
    {
        var confirmou = await Dialogo.ConfirmAsync(new MessageBoxOptions
        {
            Title = "Não participar da cotação",
            Text = string.Format(Mensagens.ConfirmarNaoParticipar, _participacao!.NumeroFormatado),
            OkButtonText = "Confirmar",
            CancelButtonText = "Cancelar",
            RenderStyle = MessageBoxRenderStyle.Danger
        });

        if (!confirmou)
            return;

        try
        {
            await RespostaServico.NaoParticiparAsync(IdCotacaoFornecedor);
            Notificacao.Sucesso(string.Format(Mensagens.NaoParticipacaoRegistrada, _participacao.NumeroFormatado));
            await CarregarAsync();
        }
        catch (Exception ex)
        {
            Notificacao.Erro(ex);
        }
    }

    private void Fechar()
    {
        Sessao.EncerrarRepresentacao();
        Navegacao.NavigateTo("/");
    }
}
