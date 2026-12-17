using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Servicos.PreenchimentoInteligente;
using PortalCompras.Utilitarios;

namespace PortalCompras.Components.Pages.Fornecedores;

/// <summary>
/// Recebe o orcamento do fornecedor (PDF ou Excel), confere se o conteudo corresponde ao tipo
/// e envia ao PreenchimentoInteligenteServico. O resultado volta para a tela por Preenchido.
/// </summary>
public partial class PreenchimentoInteligenteJanela
{
    [Inject] private PreenchimentoInteligenteServico PreenchimentoServico { get; set; } = default!;

    /// <summary>
    /// Itens da cotacao que podem ser preenchidos (os declinados ficam de fora).
    /// </summary>
    [Parameter] public List<RespostaItemModelo> Itens { get; set; } = [];
    [Parameter] public List<OpcaoCombo> Condicoes { get; set; } = [];
    [Parameter] public List<UnidadeOpcao> Unidades { get; set; } = [];

    /// <summary>
    /// Disparado com os itens preenchidos (ainda nao gravados) e as pendencias.
    /// </summary>
    [Parameter] public EventCallback<ResultadoPreenchimento> Preenchido { get; set; }

    private const int TamanhoMaximoMb = 20;
    private const long TamanhoMaximoBytes = TamanhoMaximoMb * 1024 * 1024;
    private const string FormatosAceitos = ".pdf,.xlsx";

    // Assinaturas (primeiros bytes) de cada formato aceito
    private static readonly byte[] AssinaturaPdf = "%PDF-"u8.ToArray();
    private static readonly byte[] AssinaturaZip = [0x50, 0x4B, 0x03, 0x04];

    private bool _visivel;
    private bool _lendo;
    private bool _processando;
    private ArquivoOrcamento? _arquivo;
    private string? _mensagem;
    private List<string> _erros = [];

    public void Abrir()
    {
        _arquivo = null;
        _mensagem = null;
        _erros = [];
        _visivel = true;
        StateHasChanged();
    }

    private async Task SelecionarAsync(InputFileChangeEventArgs evento)
    {
        _erros = [];
        _mensagem = null;

        var arquivo = evento.File;
        var extensao = Path.GetExtension(arquivo.Name).ToLowerInvariant();

        // Excel 97-2003 nao e lido: o fornecedor salva como .xlsx
        if (extensao == ".xls")
        {
            _erros.Add(string.Format(Mensagens.OrcamentoXlsNaoSuportado, arquivo.Name));
            return;
        }

        var (tipo, assinatura) = extensao switch
        {
            ".pdf" => ("PDF", AssinaturaPdf),
            ".xlsx" => ("Excel (.xlsx)", AssinaturaZip),
            _ => (null, null)
        };

        if (tipo is null || assinatura is null)
        {
            _erros.Add(string.Format(Mensagens.OrcamentoTipoInvalido, arquivo.Name));
            return;
        }

        if (arquivo.Size > TamanhoMaximoBytes)
        {
            _erros.Add(string.Format(Mensagens.OrcamentoMuitoGrande, arquivo.Name, TamanhoMaximoMb));
            return;
        }

        _lendo = true;
        try
        {
            await using var leitura = arquivo.OpenReadStream(TamanhoMaximoBytes);
            using var memoria = new MemoryStream();
            await leitura.CopyToAsync(memoria);
            var conteudo = memoria.ToArray();

            if (!conteudo.AsSpan().StartsWith(assinatura))
            {
                _erros.Add(string.Format(Mensagens.OrcamentoConteudoInvalido, arquivo.Name, tipo));
                return;
            }

            _arquivo = new ArquivoOrcamento
            {
                NmArquivo = arquivo.Name,
                DsTipo = tipo,
                Conteudo = conteudo
            };
            _mensagem = string.Format(Mensagens.OrcamentoSelecionado, arquivo.Name);
        }
        catch (Exception ex)
        {
            _erros.Add(NotificacaoExtensoes.MensagemErro(ex));
        }
        finally
        {
            _lendo = false;
        }
    }

    private void RemoverArquivo()
    {
        _arquivo = null;
        _mensagem = null;
        _erros = [];
    }

    private async Task ProcessarAsync()
    {
        if (_arquivo is null)
            return;

        _erros = [];
        _mensagem = Mensagens.ProcessandoOrcamento;
        _processando = true;
        try
        {
            var resultado = await PreenchimentoServico.ProcessarAsync(_arquivo, Itens, Condicoes, Unidades);

            _visivel = false;
            await Preenchido.InvokeAsync(resultado);
        }
        catch (Exception ex)
        {
            _mensagem = null;
            _erros.Add(NotificacaoExtensoes.MensagemErro(ex));
        }
        finally
        {
            _processando = false;
        }
    }

    private void Fechar()
    {
        // A chamada a IA continua no servidor mesmo com a janela fechada; espera terminar
        if (!_processando)
            _visivel = false;
    }
}
