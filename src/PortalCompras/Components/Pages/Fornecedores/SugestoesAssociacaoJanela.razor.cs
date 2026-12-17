using Microsoft.AspNetCore.Components;
using PortalCompras.Modelos;

namespace PortalCompras.Components.Pages.Fornecedores;

/// <summary>
/// Sugestoes de associacao do Preenchimento inteligente: cada linha do orcamento que ficou sem item
/// da cotacao aparece ao lado do item que pode ser o dela. Trabalha sobre a mesma lista do resultado,
/// entao a sugestao resolvida tambem sai da contagem mostrada na janela de resposta.
/// </summary>
public partial class SugestoesAssociacaoJanela
{
    /// <summary>
    /// Disparado quando o fornecedor associa a linha ao item: quem trata preenche o item da resposta.
    /// </summary>
    [Parameter] public EventCallback<SugestaoAssociacao> Associada { get; set; }

    private bool _visivel;
    private List<SugestaoAssociacao> _sugestoes = [];

    public void Abrir(List<SugestaoAssociacao> sugestoes)
    {
        _sugestoes = sugestoes;
        _visivel = true;
        StateHasChanged();
    }

    /// <summary>
    /// Associa a linha ao item e descarta as sugestoes que disputavam a mesma linha ou o mesmo item.
    /// </summary>
    private async Task AssociarAsync(SugestaoAssociacao sugestao)
    {
        await Associada.InvokeAsync(sugestao);

        _sugestoes.RemoveAll(s => s.NrLinha == sugestao.NrLinha || s.IdCotacaoItem == sugestao.IdCotacaoItem);
        FecharSeResolvidas();
    }

    private void Ignorar(SugestaoAssociacao sugestao)
    {
        _sugestoes.Remove(sugestao);
        FecharSeResolvidas();
    }

    private void FecharSeResolvidas()
    {
        if (_sugestoes.Count == 0)
            _visivel = false;
    }

    private void Fechar() => _visivel = false;
}
