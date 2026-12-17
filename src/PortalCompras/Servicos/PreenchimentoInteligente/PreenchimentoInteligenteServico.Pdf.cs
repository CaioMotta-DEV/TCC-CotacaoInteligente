using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;

namespace PortalCompras.Servicos.PreenchimentoInteligente;

/// <summary>
/// Leitura de PDF. Os dois caminhos terminam na mesma chamada a IA (extracao e associacao juntas):
/// - PDF com texto: o texto e extraido no servidor, sem custo, e vai para a IA;
/// - PDF digitalizado (so imagem): cada pagina vira uma imagem e as imagens vao para a IA.
/// O documento inteiro segue um caminho so: se o PDF tem texto, nenhuma pagina vai como imagem.
/// </summary>
public partial class PreenchimentoInteligenteServico
{
    // Abaixo disso o PDF e tratado como digitalizado (so imagem, sem camada de texto)
    private const int MinimoLetrasPdf = 20;

    // Cada pagina em imagem custa de 1,3 a 2,5 mil tokens de entrada: acima disso o PDF e recusado antes da IA
    private const int MaximoPaginasImagem = 10;

    // Ate este numero de paginas o documento vai numa chamada so. Acima, uma chamada por pagina, todas ao mesmo tempo:
    // inteiro numa chamada, um orcamento de 75 itens estourou o tempo ou voltou so com a primeira pagina, e um grupo
    // de 2 paginas com ~55 linhas tambem voltou pela metade.
    // shortcut: um item que comeca numa pagina e termina na seguinte e lido pela metade em cada chamada; raro nos layouts testados.
    private const int PaginasChamadaUnica = 2;

    private async Task<Extracao> ExtrairPdfAsync(ArquivoOrcamento arquivo, List<RespostaItemModelo> itens, List<OpcaoCombo> condicoes)
    {
        var (paginas, letras) = LeitorPdf.Ler(arquivo.Conteudo);
        var paginasPorChamada = paginas.Count <= PaginasChamadaUnica ? PaginasChamadaUnica : 1;

        if (letras >= MinimoLetrasPdf)
        {
            var partes = await Task.WhenAll(paginas.Chunk(paginasPorChamada).Select(grupo =>
                ExtrairDocumentoAsync(arquivo, string.Concat(grupo), grupo.Length, itens, condicoes, UsoIa.Nenhum)));

            return new Extracao(Juntar(partes), paginas.Count, MetodoLeitura.TextoCompleto, SomarUso(partes));
        }

        // PDF digitalizado: o limite de paginas e conferido antes de gastar qualquer token
        if (paginas.Count > MaximoPaginasImagem)
            throw new InvalidOperationException(string.Format(Mensagens.OrcamentoDigitalizadoMuitasPaginas,
                arquivo.NmArquivo, paginas.Count, MaximoPaginasImagem));

        var imagens = LeitorPdf.RenderizarPaginas(arquivo.Conteudo);

        // No lugar do texto extraido vai um aviso de que as paginas seguem como imagem, na ordem
        var partesImagem = await Task.WhenAll(imagens.Chunk(paginasPorChamada).Select(grupo =>
            ExtrairDocumentoAsync(arquivo, PromptsIa.TextoPdfDigitalizado, grupo.Length, itens, condicoes, UsoIa.Nenhum, [.. grupo])));

        // Cada chamada numera as proprias imagens a partir de 1: volta para a pagina do documento
        for (var i = 1; i < partesImagem.Length; i++)
            foreach (var item in partesImagem[i].Orcamento.Itens.Where(item => item.NrPagina is not null))
                item.NrPagina += i * paginasPorChamada;

        return new Extracao(Juntar(partesImagem), paginas.Count, MetodoLeitura.ImagemPaginas, SomarUso(partesImagem));
    }

    /// <summary>
    /// Junta o que cada grupo de paginas devolveu: os itens na ordem do documento e, de cada dado geral,
    /// o primeiro grupo que o informa (o cabecalho fica no inicio, as condicoes costumam ficar no fim).
    /// Item repetido entre grupos e sugestao ja preenchida sao tratados depois, no preenchimento.
    /// </summary>
    private static OrcamentoExtraido Juntar((OrcamentoExtraido Orcamento, UsoIa Uso)[] partes)
    {
        var documentos = partes.Select(p => p.Orcamento.Documento).ToList();

        return new OrcamentoExtraido
        {
            Itens = [.. partes.SelectMany(p => p.Orcamento.Itens)],
            Documento = new DocumentoExtraido
            {
                NrOrcamento = documentos.Select(d => d.NrOrcamento).FirstOrDefault(v => v is not null),
                DtEmissao = documentos.Select(d => d.DtEmissao).FirstOrDefault(v => v is not null),
                DsCondicaoPagamento = documentos.Select(d => d.DsCondicaoPagamento).FirstOrDefault(v => v is not null),
                IdCondicaoPagamento = documentos.Select(d => d.IdCondicaoPagamento).FirstOrDefault(v => v is not null),
                CdTipoFrete = documentos.Select(d => d.CdTipoFrete).FirstOrDefault(v => v is not null),
                VlFrete = documentos.Select(d => d.VlFrete).FirstOrDefault(v => v is not null),
                Prazo = documentos.Select(d => d.Prazo).FirstOrDefault(v => v is not null)
            }
        };
    }

    private static UsoIa SomarUso((OrcamentoExtraido Orcamento, UsoIa Uso)[] partes) =>
        partes.Aggregate(UsoIa.Nenhum, (total, parte) => total.Somar(parte.Uso.QtTokensEntrada, parte.Uso.QtTokensSaida));
}
