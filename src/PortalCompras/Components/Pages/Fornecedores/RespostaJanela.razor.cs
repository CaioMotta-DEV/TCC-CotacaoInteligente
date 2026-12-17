using Microsoft.AspNetCore.Components;
using PortalCompras.Components.Shared;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Servicos;
using PortalCompras.Utilitarios;

namespace PortalCompras.Components.Pages.Fornecedores;

/// <summary>
/// Janela de resposta. Trabalha com copias dos itens: fechar sem salvar nao altera a tela.
/// Os anexos sao a excecao: sao gravados assim que enviados.
/// </summary>
public partial class RespostaJanela
{
    private const int ItensPorPagina = 3;

    [Inject] private RespostaServico RespostaServico { get; set; } = default!;

    [Parameter, EditorRequired] public int IdCotacaoFornecedor { get; set; }
    [Parameter] public ParticipacaoCotacao? Participacao { get; set; }
    [Parameter] public List<OpcaoCombo> Condicoes { get; set; } = [];
    [Parameter] public List<OpcaoCombo> Moedas { get; set; } = [];
    [Parameter] public List<UnidadeOpcao> Unidades { get; set; } = [];

    /// <summary>
    /// Disparado apos salvar, com a quantidade de itens respondidos.
    /// </summary>
    [Parameter] public EventCallback<int> Salvo { get; set; }

    /// <summary>
    /// Disparado quando os anexos da proposta de um item mudam (id do item, quantidade de anexos).
    /// </summary>
    [Parameter] public EventCallback<(int IdCotacaoItem, int Quantidade)> AnexosPropostaAlterados { get; set; }

    private static readonly List<OpcaoEnum<OrigemMaterial>> _origens = EnumExtensoes.ListarOpcoes<OrigemMaterial>();
    private static readonly List<OpcaoEnum<TipoFrete>> _tiposFrete = EnumExtensoes.ListarOpcoes<TipoFrete>();
    private static readonly List<OpcaoEnum<TipoDesconto>> _tiposDesconto = EnumExtensoes.ListarOpcoes<TipoDesconto>();
    private static readonly List<OpcaoEnum<ModoImposto>> _modosImposto = EnumExtensoes.ListarOpcoes<ModoImposto>();
    private static readonly List<OpcaoSimNao> _opcoesSimNao = OpcaoSimNao.Listar();

    private bool _visivel;
    private bool _salvando;
    private bool _emLote;
    private int _paginaAtual;
    private List<RespostaItemModelo> _itens = [];
    private List<string> _erros = [];

    // Resultado do Preenchimento inteligente, quando a janela foi aberta por ele
    private ResultadoPreenchimento? _preenchimento;

    private AnexosJanela _janelaAnexos = default!;
    private SugestoesAssociacaoJanela _janelaSugestoes = default!;
    private RespostaItemModelo? _itemDosAnexos;
    private TipoAnexo _tipoAnexoAberto;

    // Valores do painel "Aplicar a todos os itens"
    private int? _padraoIdCondicao;
    private int? _padraoPrazo;
    private decimal? _padraoIcms;
    private decimal? _padraoIpi;

    private string Titulo => _preenchimento is not null
        ? $"Preenchimento inteligente - Cotação {Participacao?.NumeroFormatado} - {_itens.Count} item(ns)"
        : _emLote
        ? $"Propostas em lote - Cotação {Participacao?.NumeroFormatado} - {_itens.Count} item(ns)"
        : $"Responder item {_itens.FirstOrDefault()?.NrSequencia} - Cotação {Participacao?.NumeroFormatado}";

    private string SiglaUnidade(int? idUnidade) =>
        Unidades.FirstOrDefault(u => u.IdUnidadeMedida == idUnidade)?.SgUnidade ?? string.Empty;

    private List<string> AvisosDoItem(RespostaItemModelo item) =>
        _preenchimento?.AvisosPorItem.GetValueOrDefault(item.IdCotacaoItem) ?? [];

    private int TotalPaginas => Math.Max(1, (int)Math.Ceiling(_itens.Count / (double)ItensPorPagina));

    private IEnumerable<RespostaItemModelo> ItensDaPagina =>
        _itens.Skip(_paginaAtual * ItensPorPagina).Take(ItensPorPagina);

    public void Abrir(List<RespostaItemModelo> itens, bool respostaEmLote, ResultadoPreenchimento? preenchimento = null)
    {
        _itens = itens.Select(i => i.Copiar()).ToList();
        _emLote = respostaEmLote;
        _preenchimento = preenchimento;
        _paginaAtual = 0;
        _erros = [];
        _padraoIdCondicao = null;
        _padraoPrazo = null;
        _padraoIcms = null;
        _padraoIpi = null;

        _visivel = true;
        StateHasChanged();
    }

    // ---------- Sugestoes de associacao ----------

    private void AbrirSugestoes() => _janelaSugestoes.Abrir(_preenchimento?.Sugestoes ?? []);

    /// <summary>
    /// Troca o item da janela pela copia que o Preenchimento inteligente deixou pronta com a linha
    /// do orcamento e baixa as pendencias que a associacao resolveu. Continua sem gravar nada:
    /// o item fica preenchido na tela para o fornecedor revisar e salvar.
    /// </summary>
    private void AoAssociarSugestao(SugestaoAssociacao sugestao)
    {
        var indice = _itens.FindIndex(i => i.IdCotacaoItem == sugestao.IdCotacaoItem);
        if (indice < 0 || _preenchimento is null)
            return;

        _itens[indice] = sugestao.Item.Copiar();

        foreach (var pendencia in sugestao.PendenciasResolvidas)
            _preenchimento.Pendencias.Remove(pendencia);

        foreach (var aviso in sugestao.Avisos)
            _preenchimento.AdicionarAviso(sugestao.IdCotacaoItem, aviso);

        if (sugestao.Item.VlUnitario > 0)
            _preenchimento.QtItensPreenchidos++;

        // Abre a pagina do item associado, para o fornecedor conferir os valores que entraram
        _paginaAtual = indice / ItensPorPagina;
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
            if (_padraoIcms.HasValue && item.CdModoIcms != ModoImposto.Isento) item.PcIcms = _padraoIcms;
            if (_padraoIpi.HasValue && item.CdModoIpi != ModoImposto.Isento) item.PcIpi = _padraoIpi;
        }
    }

    /// <summary>
    /// Botao ">>": copia o campo do item de origem para todos os outros itens da janela (todas as paginas).
    /// </summary>
    private void Replicar(RespostaItemModelo origem, Action<RespostaItemModelo, RespostaItemModelo> copiar)
    {
        foreach (var destino in _itens.Where(i => i != origem))
            copiar(origem, destino);
    }

    private static void CopiarIcms(RespostaItemModelo origem, RespostaItemModelo destino)
    {
        destino.FlIcmsSt = origem.FlIcmsSt;
        destino.PcBaseIcms = origem.PcBaseIcms;
        destino.PcIcms = origem.PcIcms;
        destino.CdModoIcms = origem.CdModoIcms;
    }

    private static void AlterarModoIcms(RespostaItemModelo item, ModoImposto? modo)
    {
        item.CdModoIcms = modo;
        if (modo == ModoImposto.Isento)
        {
            item.PcIcms = null;
            item.FlIcmsSt = false;
        }
    }

    // ---------- Anexos ----------

    private async Task AbrirAnexosPropostaAsync(RespostaItemModelo item)
    {
        _itemDosAnexos = item;
        _tipoAnexoAberto = TipoAnexo.Proposta;
        await _janelaAnexos.AbrirAsync(TipoAnexo.Proposta, item.IdCotacaoItem, IdCotacaoFornecedor,
            $"Anexos da proposta - Item {item.NrSequencia}", somenteLeitura: false);
    }

    private async Task AbrirAnexosItemAsync(RespostaItemModelo item)
    {
        _itemDosAnexos = item;
        _tipoAnexoAberto = TipoAnexo.ItemCotacao;
        await _janelaAnexos.AbrirAsync(TipoAnexo.ItemCotacao, item.IdCotacaoItem, null,
            $"Anexos do item {item.NrSequencia} da cotação", somenteLeitura: true);
    }

    private async Task AoAlterarAnexosAsync(int quantidade)
    {
        if (_itemDosAnexos is null || _tipoAnexoAberto != TipoAnexo.Proposta)
            return;

        _itemDosAnexos.QtAnexosProposta = quantidade;
        await AnexosPropostaAlterados.InvokeAsync((_itemDosAnexos.IdCotacaoItem, quantidade));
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
