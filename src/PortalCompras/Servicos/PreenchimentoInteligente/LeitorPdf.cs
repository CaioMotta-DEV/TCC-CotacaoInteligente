using System.Text;
using PDFtoImage;
using SkiaSharp;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace PortalCompras.Servicos.PreenchimentoInteligente;

/// <summary>
/// Le o PDF no proprio servidor (sem custo de IA): extrai o texto pagina a pagina ou,
/// no PDF digitalizado, transforma cada pagina em imagem para a IA ler.
/// </summary>
public static class LeitorPdf
{
    // Distancia vertical maxima (em pontos) para duas palavras ficarem na mesma linha
    private const double ToleranciaLinha = 3;

    // Espaco horizontal (em pontos) a partir do qual a proxima palavra e outra coluna
    private const double EspacoColuna = 6;

    // Resolucao da imagem de cada pagina: legivel para a IA sem passar do limite que os provedores
    // aceitam por imagem (acima disso o provedor reduz a imagem e a resolucao extra nao vira informacao)
    private const int DpiImagem = 150;

    // Qualidade do JPEG: so muda o tamanho do envio, nao a quantidade de tokens
    private const int QualidadeJpeg = 85;

    /// <summary>
    /// Retorna o texto de cada pagina, ja com o marcador da pagina, e a quantidade de letras.
    /// PDF digitalizado (so imagem) volta com zero letras.
    /// </summary>
    public static (List<string> Paginas, int QtLetras) Ler(byte[] conteudo)
    {
        using var documento = PdfDocument.Open(conteudo);

        var paginas = new List<string>();
        var letras = 0;

        foreach (var pagina in documento.GetPages())
        {
            letras += pagina.Letters.Count;

            var texto = new StringBuilder();
            texto.AppendLine($"--- Página {pagina.Number} ---");
            foreach (var linha in MontarLinhas(pagina))
                texto.AppendLine(linha);

            paginas.Add(texto.ToString());
        }

        return (paginas, letras);
    }

    /// <summary>
    /// PDF digitalizado: desenha cada pagina como imagem JPEG em tons de cinza, na ordem do documento.
    /// A cor nao ajuda a ler um orcamento e o cinza deixa o arquivo menor.
    /// </summary>
    public static List<byte[]> RenderizarPaginas(byte[] conteudo)
    {
        // CA1416 avisa que o PDFium (o motor que desenha a pagina) nao existe em todas as plataformas do .NET.
        // Ele existe no Windows, no Linux e no macOS, que sao onde o portal roda.
#pragma warning disable CA1416
        var opcoes = new RenderOptions(Dpi: DpiImagem, Grayscale: true);
        var quantidade = Conversion.GetPageCount(conteudo);
        var paginas = new List<byte[]>(quantidade);

        for (var pagina = 0; pagina < quantidade; pagina++)
        {
            using var imagem = Conversion.ToImage(conteudo, pagina, options: opcoes);
            using var jpeg = imagem.Encode(SKEncodedImageFormat.Jpeg, QualidadeJpeg);
            paginas.Add(jpeg.ToArray());
        }
#pragma warning restore CA1416

        return paginas;
    }

    /// <summary>
    /// A extracao padrao pode embaralhar as colunas de uma tabela. Aqui as palavras sao agrupadas
    /// pela altura (Y) e ordenadas da esquerda para a direita, reconstruindo cada linha;
    /// um espaco largo entre palavras vira " | " para a IA enxergar as colunas.
    /// </summary>
    private static IEnumerable<string> MontarLinhas(Page pagina)
    {
        var linhas = new List<List<Word>>();

        foreach (var palavra in pagina.GetWords().OrderByDescending(p => p.BoundingBox.Bottom))
        {
            var linha = linhas.FirstOrDefault(l => Math.Abs(l[0].BoundingBox.Bottom - palavra.BoundingBox.Bottom) < ToleranciaLinha);

            if (linha is null)
                linhas.Add([palavra]);
            else
                linha.Add(palavra);
        }

        foreach (var linha in linhas)
        {
            var palavras = linha.OrderBy(p => p.BoundingBox.Left).ToList();
            var texto = new StringBuilder(palavras[0].Text);

            for (var i = 1; i < palavras.Count; i++)
            {
                var espaco = palavras[i].BoundingBox.Left - palavras[i - 1].BoundingBox.Right;
                texto.Append(espaco > EspacoColuna ? " | " : " ").Append(palavras[i].Text);
            }

            yield return texto.ToString();
        }
    }
}
