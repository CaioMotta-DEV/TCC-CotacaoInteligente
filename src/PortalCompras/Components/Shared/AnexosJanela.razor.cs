using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Servicos;
using PortalCompras.Utilitarios;

namespace PortalCompras.Components.Shared;

/// <summary>
/// Lista, inclui e remove anexos. Os arquivos sao gravados no banco assim que enviados.
/// </summary>
public partial class AnexosJanela
{
    private const int MaximoArquivosPorEnvio = 10;

    [Inject] private AnexoServico AnexoServico { get; set; } = default!;
    [Inject] private IToastNotificationService Notificacao { get; set; } = default!;

    /// <summary>
    /// Disparado quando a lista muda, com a quantidade atual de anexos.
    /// </summary>
    [Parameter] public EventCallback<int> Alterado { get; set; }

    private bool _visivel;
    private bool _enviando;
    private bool _somenteLeitura;
    private string _titulo = string.Empty;
    private TipoAnexo _tipo;
    private int _idCotacaoItem;
    private int? _idCotacaoFornecedor;
    private List<AnexoModelo> _anexos = [];
    private List<string> _erros = [];

    public async Task AbrirAsync(TipoAnexo tipo, int idCotacaoItem, int? idCotacaoFornecedor, string titulo, bool somenteLeitura)
    {
        _tipo = tipo;
        _idCotacaoItem = idCotacaoItem;
        _idCotacaoFornecedor = idCotacaoFornecedor;
        _titulo = titulo;
        _somenteLeitura = somenteLeitura;
        _erros = [];

        try
        {
            await CarregarAsync();
            _visivel = true;
        }
        catch (Exception ex)
        {
            Notificacao.Erro(ex);
        }

        StateHasChanged();
    }

    private async Task CarregarAsync() =>
        _anexos = await AnexoServico.ListarAsync(_tipo, _idCotacaoItem, _idCotacaoFornecedor);

    private async Task IncluirAsync(InputFileChangeEventArgs evento)
    {
        _erros = [];
        _enviando = true;
        var incluidos = 0;

        try
        {
            foreach (var arquivo in evento.GetMultipleFiles(MaximoArquivosPorEnvio))
            {
                var erro = AnexoServico.ValidarArquivo(arquivo.Name, arquivo.Size);
                if (erro is not null)
                {
                    _erros.Add(erro);
                    continue;
                }

                await using var leitura = arquivo.OpenReadStream(AnexoServico.TamanhoMaximoBytes);
                using var memoria = new MemoryStream();
                await leitura.CopyToAsync(memoria);

                await AnexoServico.IncluirAsync(_tipo, _idCotacaoItem, _idCotacaoFornecedor,
                    arquivo.Name, arquivo.ContentType, memoria.ToArray());
                incluidos++;
            }

            if (incluidos > 0)
            {
                Notificacao.Sucesso(string.Format(Mensagens.AnexosIncluidos, incluidos));
                await CarregarAsync();
                await Alterado.InvokeAsync(_anexos.Count);
            }
        }
        catch (Exception ex)
        {
            _erros.Add(NotificacaoExtensoes.MensagemErro(ex));
        }
        finally
        {
            _enviando = false;
        }
    }

    private async Task ExcluirAsync(AnexoModelo anexo)
    {
        try
        {
            await AnexoServico.ExcluirAsync(_tipo, anexo.IdAnexo);
            Notificacao.Sucesso(string.Format(Mensagens.AnexoExcluido, anexo.NmArquivo));
            await CarregarAsync();
            await Alterado.InvokeAsync(_anexos.Count);
        }
        catch (Exception ex)
        {
            _erros = [NotificacaoExtensoes.MensagemErro(ex)];
        }
    }

    private void Fechar() => _visivel = false;
}
