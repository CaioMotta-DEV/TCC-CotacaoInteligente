using Microsoft.AspNetCore.Components;
using PortalCompras.Modelos;
using PortalCompras.Servicos;
using PortalCompras.Utilitarios;

namespace PortalCompras.Components.Pages.Fornecedores;

/// <summary>
/// Janela de resposta. Trabalha com copias dos itens: fechar sem salvar nao altera a tela.
/// </summary>
public partial class RespostaJanela
{
    private const int ItensPorPagina = 3;

    [Inject] private RespostaServico RespostaServico { get; set; } = default!;

    [Parameter, EditorRequired] public int IdCotacaoFornecedor { get; set; }
    [Parameter] public List<OpcaoCombo> Condicoes { get; set; } = [];

    /// <summary>
    /// Disparado apos salvar, com a quantidade de itens respondidos.
    /// </summary>
    [Parameter] public EventCallback<int> Salvo { get; set; }

    private bool _visivel;
    private bool _salvando;
    private bool _emLote;
    private int _paginaAtual;
    private List<RespostaItemModelo> _itens = [];
    private List<string> _erros = [];

    // Valores do painel "Aplicar a todos os itens"
    private int? _padraoIdCondicao;
    private int? _padraoPrazo;
    private decimal? _padraoIcms;
    private decimal? _padraoIpi;

    private string Titulo => _emLote
        ? $"Responder todas - {_itens.Count} item(ns)"
        : $"Responder item {_itens.FirstOrDefault()?.NrSequencia}";

    private int TotalPaginas => Math.Max(1, (int)Math.Ceiling(_itens.Count / (double)ItensPorPagina));

    private IEnumerable<RespostaItemModelo> ItensDaPagina =>
        _itens.Skip(_paginaAtual * ItensPorPagina).Take(ItensPorPagina);

    public void Abrir(List<RespostaItemModelo> itens, bool respostaEmLote)
    {
        _itens = itens.Select(i => i.Copiar()).ToList();
        _emLote = respostaEmLote;
        _paginaAtual = 0;
        _erros = [];
        _padraoIdCondicao = null;
        _padraoPrazo = null;
        _padraoIcms = null;
        _padraoIpi = null;

        _visivel = true;
        StateHasChanged();
    }

    /// <summary>
    /// Copia os valores preenchidos no painel para todos os itens da janela.
    /// </summary>
    private void AplicarATodos()
    {
        foreach (var item in _itens)
        {
            if (_padraoIdCondicao.HasValue) item.IdCondicaoPagamento = _padraoIdCondicao;
            if (_padraoPrazo.HasValue) item.QtPrazoEntrega = _padraoPrazo;
            if (_padraoIcms.HasValue) item.PcIcms = _padraoIcms;
            if (_padraoIpi.HasValue) item.PcIpi = _padraoIpi;
        }
    }

    private void Fechar() => _visivel = false;

    private async Task SalvarAsync()
    {
        _erros = RespostaServico.ValidarRespostas(_itens, _emLote);
        if (_erros.Count > 0)
            return;

        _salvando = true;
        try
        {
            var quantidade = await RespostaServico.SalvarRespostasAsync(IdCotacaoFornecedor, _itens);

            _visivel = false;
            await Salvo.InvokeAsync(quantidade);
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
}
