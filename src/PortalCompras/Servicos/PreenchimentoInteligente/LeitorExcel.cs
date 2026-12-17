using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using PortalCompras.Resources;

namespace PortalCompras.Servicos.PreenchimentoInteligente;

/// <summary>
/// Le a planilha (.xlsx) no proprio servidor, sem custo de IA. Cada aba vira uma lista de linhas
/// com as celulas preenchidas; a IA so ve um trecho (o mapa) e o codigo le os valores das celulas.
/// </summary>
public static class LeitorExcel
{
    // Celulas longas (instrucoes, textos institucionais) sao cortadas na amostra enviada a IA
    private const int TamanhoMaximoCelulaAmostra = 200;

    // Linhas antes da tabela (titulo, instrucoes, cabecalho) e linhas finais (totais, condicoes) da amostra
    private const int MaximoLinhasCabecalho = 40;
    private const int LinhasRodape = 10;

    /// <summary>
    /// Abre a planilha e devolve as abas com pelo menos uma celula preenchida.
    /// Celula com formula traz o resultado gravado no arquivo (o que o fornecedor viu no Excel).
    /// </summary>
    public static List<AbaLida> Ler(byte[] conteudo, string nmArquivo)
    {
        XLWorkbook pasta;
        try
        {
            pasta = new XLWorkbook(new MemoryStream(conteudo));
        }
        catch (Exception)
        {
            // Arquivo corrompido, protegido por senha ou que nao e uma pasta de trabalho do Excel
            throw new InvalidOperationException(string.Format(Mensagens.OrcamentoPlanilhaInvalida, nmArquivo));
        }

        using (pasta)
        {
            var abas = new List<AbaLida>();

            foreach (var aba in pasta.Worksheets)
            {
                var linhas = new List<LinhaLida>();

                foreach (var linha in aba.RowsUsed())
                {
                    var celulas = linha.CellsUsed().Select(LerCelula).OfType<CelulaLida>().ToList();
                    if (celulas.Count > 0)
                        linhas.Add(new LinhaLida(linha.RowNumber(), celulas));
                }

                if (linhas.Count > 0)
                    abas.Add(new AbaLida(aba.Name, linhas));
            }

            if (abas.Count == 0)
                throw new InvalidOperationException(string.Format(Mensagens.OrcamentoPlanilhaVazia, nmArquivo));

            return abas;
        }
    }

    /// <summary>
    /// Trecho enviado a IA para descobrir o mapa: de cada aba, o que vem antes da tabela,
    /// as primeiras linhas de itens e as ultimas linhas (onde ficam totais e condicoes gerais).
    /// </summary>
    public static string MontarAmostra(List<AbaLida> abas, int linhasItens)
    {
        var texto = new StringBuilder();

        foreach (var aba in abas)
        {
            texto.AppendLine($"--- Aba \"{aba.NmAba}\" ({aba.Linhas.Count} linha(s) preenchida(s)) ---");

            var inicio = aba.Linhas.FindIndex(PareceItem);
            if (inicio < 0)
                inicio = Math.Min(aba.Linhas.Count, MaximoLinhasCabecalho);

            var indices = new SortedSet<int>();
            for (var i = Math.Max(0, inicio - MaximoLinhasCabecalho); i < Math.Min(aba.Linhas.Count, inicio + linhasItens); i++)
                indices.Add(i);
            for (var i = Math.Max(0, aba.Linhas.Count - LinhasRodape); i < aba.Linhas.Count; i++)
                indices.Add(i);

            var anterior = -1;
            foreach (var i in indices)
            {
                if (i > anterior + 1)
                    texto.AppendLine($"(linhas {aba.Linhas[anterior + 1].NrLinha} a {aba.Linhas[i - 1].NrLinha} omitidas)");

                texto.AppendLine(FormatarLinha(aba.Linhas[i], TamanhoMaximoCelulaAmostra));
                anterior = i;
            }
        }

        return texto.ToString();
    }

    /// <summary>
    /// A planilha inteira em texto, para quando o mapa nao funciona e a IA precisa extrair os itens.
    /// </summary>
    public static string MontarTexto(List<AbaLida> abas)
    {
        var texto = new StringBuilder();

        foreach (var aba in abas)
        {
            texto.AppendLine($"--- Aba \"{aba.NmAba}\" ---");
            foreach (var linha in aba.Linhas)
                texto.AppendLine(FormatarLinha(linha, int.MaxValue));
        }

        return texto.ToString();
    }

    /// <summary>
    /// "Linha 22: B=1 | F=CANETA AZUL | H=150": o numero da linha e a letra da coluna
    /// sao as referencias que a IA devolve no mapa.
    /// </summary>
    private static string FormatarLinha(LinhaLida linha, int tamanhoMaximoCelula) =>
        $"Linha {linha.NrLinha}: " + string.Join(" | ", linha.Celulas.Select(c =>
            $"{c.Coluna}={(c.Texto.Length <= tamanhoMaximoCelula ? c.Texto : c.Texto[..tamanhoMaximoCelula] + "...")}"));

    /// <summary>
    /// Primeira linha com cara de item (texto e pelo menos dois numeros): onde a tabela provavelmente comeca.
    /// </summary>
    private static bool PareceItem(LinhaLida linha) =>
        linha.Celulas.Count(c => c.Numero is not null) >= 2 && linha.Celulas.Any(c => c.Numero is null);

    private static CelulaLida? LerCelula(IXLCell celula)
    {
        var valor = celula.HasFormula ? celula.CachedValue : celula.Value;
        var coluna = celula.Address.ColumnLetter;

        switch (valor.Type)
        {
            case XLDataType.Number:
                // Celula formatada como porcentagem guarda a fracao (0,18 = 18%)
                var percentual = celula.Style.NumberFormat.Format.Contains('%') || celula.Style.NumberFormat.NumberFormatId is 9 or 10;
                var numero = (decimal)valor.GetNumber();
                numero = Math.Round(percentual ? numero * 100 : numero, 6);
                var texto = numero.ToString("0.######", CultureInfo.InvariantCulture);
                return new CelulaLida(coluna, percentual ? texto + "%" : texto, numero, percentual);

            case XLDataType.Text:
                var conteudo = string.Join(' ', valor.GetText().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                return conteudo.Length == 0 ? null : new CelulaLida(coluna, conteudo, null, false);

            case XLDataType.DateTime:
                return new CelulaLida(coluna, valor.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), null, false);

            case XLDataType.Boolean:
                return new CelulaLida(coluna, valor.GetBoolean() ? "true" : "false", null, false);

            default:
                // Vazia ou com erro (#DIV/0!, #REF!...)
                return null;
        }
    }
}

/// <summary>
/// Aba da planilha com as linhas que tem alguma celula preenchida, na ordem da planilha.
/// </summary>
public sealed record AbaLida(string NmAba, List<LinhaLida> Linhas);

/// <summary>
/// Linha da planilha (NrLinha = numero da linha no Excel) com as celulas preenchidas, da esquerda para a direita.
/// </summary>
public sealed record LinhaLida(int NrLinha, List<CelulaLida> Celulas)
{
    public CelulaLida? Celula(string? coluna) =>
        coluna is null ? null : Celulas.FirstOrDefault(c => c.Coluna.Equals(coluna, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Celula lida: Texto e como aparece para a IA; Numero so vem em celula numerica
/// (ja em percentual quando a celula e formatada como porcentagem).
/// </summary>
public sealed record CelulaLida(string Coluna, string Texto, decimal? Numero, bool FlPercentual);
