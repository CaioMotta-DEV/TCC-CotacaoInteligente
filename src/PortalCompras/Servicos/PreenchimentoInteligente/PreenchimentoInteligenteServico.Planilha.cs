using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;

namespace PortalCompras.Servicos.PreenchimentoInteligente;

/// <summary>
/// Leitura de planilha (.xlsx) por mapa de colunas, em cascata:
/// 1. a IA ve so o cabecalho, as primeiras linhas de itens e o rodape, e devolve o mapa (qual coluna e cada campo);
/// 2. o codigo le os valores de todas as linhas direto das celulas, sem IA;
/// 3. o codigo associa pelo codigo do material do cliente, e so as linhas que sobram vao para a IA associar.
/// Se o mapa nao funciona, a planilha inteira vai como texto para a IA, como no PDF.
/// </summary>
public partial class PreenchimentoInteligenteServico
{
    private const string NomeEsquemaMapa = "mapa_planilha";
    private const string NomeEsquemaAssociacao = "associacao";

    // Linhas de itens mostradas a IA para ela descobrir as colunas; as demais o codigo le sozinho
    private const int LinhasAmostraItens = 15;

    // Faixa aceita para total / (quantidade x unitario) na conferencia do mapa (desconto ate 50%, acrescimos ate 50%)
    private const decimal RazaoMinimaTotal = 0.5m;
    private const decimal RazaoMaximaTotal = 1.5m;

    private static readonly Regex LetraColuna = new("^[A-Z]{1,3}$", RegexOptions.Compiled);
    private static readonly CultureInfo CulturaBrasil = CultureInfo.GetCultureInfo("pt-BR");

    private async Task<Extracao> ExtrairPlanilhaAsync(ArquivoOrcamento arquivo, List<RespostaItemModelo> itens, List<OpcaoCombo> condicoes)
    {
        var abas = LeitorExcel.Ler(arquivo.Conteudo, arquivo.NmArquivo);

        // Etapa 1: mapa das colunas (IA, so com a amostra)
        var mensagem = string.Format(PromptsIa.MensagemMapaPlanilha,
            SerializarCondicoes(condicoes),
            arquivo.NmArquivo,
            abas.Count,
            LeitorExcel.MontarAmostra(abas, LinhasAmostraItens));

        var (json, tokensEntrada, tokensSaida) = await _clienteIa.GerarJsonAsync(
            PromptsIa.InstrucoesMapaPlanilha, mensagem, NomeEsquemaMapa, PromptsIa.EsquemaMapaPlanilha);

        var uso = UsoIa.Nenhum.Somar(tokensEntrada, tokensSaida);
        var mapa = Desserializar<MapaPlanilha>(json);
        _logger.LogDebug("Preenchimento inteligente: mapa da planilha {Arquivo}: {Mapa}", arquivo.NmArquivo, json);

        // Etapa 2: valores lidos das celulas (sem IA)
        var aba = abas.FirstOrDefault(a => a.NmAba.Equals(mapa.NmAba?.Trim(), StringComparison.OrdinalIgnoreCase));
        var falha = ValidarMapa(mapa, aba);
        var linhas = falha is null ? LerItensPlanilha(mapa, aba!) : [];

        if (falha is null && linhas.Count == 0)
            falha = "nenhuma linha de item lida com o mapa";

        falha ??= ConferirContas(linhas);

        // Plano B: o mapa nao serviu, a planilha inteira vai como texto para a IA extrair os itens
        if (falha is not null)
        {
            _logger.LogWarning("Preenchimento inteligente: mapa da planilha {Arquivo} descartado ({Motivo}). A planilha inteira vai para a IA.",
                arquivo.NmArquivo, falha);

            var (orcamento, usoTexto) = await ExtrairDocumentoAsync(arquivo, LeitorExcel.MontarTexto(abas), abas.Count, itens, condicoes, uso);
            return new Extracao(orcamento, abas.Count, MetodoLeitura.TextoCompleto, usoTexto);
        }

        // Etapa 3: associacao pelo codigo e, para o que sobrar, pela IA
        var qtPorCodigo = AssociarPorCodigo(linhas, itens);
        uso = await AssociarPorIaAsync(linhas, itens, uso);

        var documento = new OrcamentoExtraido { Documento = mapa.Documento ?? new DocumentoExtraido(), Itens = linhas };
        return new Extracao(documento, 1, MetodoLeitura.MapaColunas, uso, qtPorCodigo);
    }

    /// <summary>
    /// O mapa so e usado se apontar para uma aba e colunas que existem e trouxer a coluna da descricao.
    /// Devolve o motivo da recusa, ou null quando o mapa e valido.
    /// </summary>
    private static string? ValidarMapa(MapaPlanilha mapa, AbaLida? aba)
    {
        if (aba is null)
            return $"aba \"{mapa.NmAba}\" nao existe";

        if (mapa.Colunas is null || string.IsNullOrWhiteSpace(mapa.Colunas.DsProduto))
            return "sem a coluna da descricao";

        var invalida = mapa.Colunas.Todas().FirstOrDefault(c => c is not null && !LetraColuna.IsMatch(c.Trim().ToUpperInvariant()));
        if (invalida is not null)
            return $"coluna \"{invalida}\" invalida";

        if (mapa.NrLinhaInicial < 1 || mapa.NrLinhaInicial > aba.Linhas[^1].NrLinha)
            return $"linha inicial {mapa.NrLinhaInicial} fora da aba";

        if (mapa.NrLinhaFinal < mapa.NrLinhaInicial)
            return $"linha final {mapa.NrLinhaFinal} antes da inicial";

        return null;
    }

    /// <summary>
    /// Confere o mapa pelas contas: com a coluna certa, quantidade x unitario fica perto do total da linha.
    /// A faixa e larga para aceitar desconto e imposto somado ao total; o que fica fora dela e coluna trocada
    /// (ex.: numero da linha no lugar da quantidade). Mapa que erra a maioria das linhas e descartado.
    /// </summary>
    private static string? ConferirContas(List<ItemExtraido> linhas)
    {
        var conferiveis = linhas.Where(l => l.QtOfertada > 0 && l.VlUnitario > 0 && l.VlTotal > 0).ToList();
        if (conferiveis.Count == 0)
            return null;

        var erradas = conferiveis.Count(l =>
        {
            var razao = l.VlTotal!.Value / (l.QtOfertada!.Value * l.VlUnitario!.Value);
            return razao < RazaoMinimaTotal || razao > RazaoMaximaTotal;
        });

        return erradas * 2 > conferiveis.Count
            ? $"quantidade x unitario longe do total em {erradas} de {conferiveis.Count} linha(s)"
            : null;
    }

    /// <summary>
    /// Percorre a tabela a partir da linha inicial. Sem linha final no mapa, a tabela termina
    /// na primeira linha preenchida que nao e item (ex.: TOTAL ou as condicoes abaixo da tabela).
    /// </summary>
    private static List<ItemExtraido> LerItensPlanilha(MapaPlanilha mapa, AbaLida aba)
    {
        var itens = new List<ItemExtraido>();

        foreach (var linha in aba.Linhas.Where(l => l.NrLinha >= mapa.NrLinhaInicial && (mapa.NrLinhaFinal is null || l.NrLinha <= mapa.NrLinhaFinal)))
        {
            var item = LerLinhaPlanilha(linha, mapa);
            if (item is not null)
                itens.Add(item);
            else if (mapa.NrLinhaFinal is null && itens.Count > 0)
                break;
        }

        return itens;
    }

    /// <summary>
    /// Monta o item com os valores das celulas. A linha so e item se tiver descricao e quantidade ou preco.
    /// </summary>
    private static ItemExtraido? LerLinhaPlanilha(LinhaLida linha, MapaPlanilha mapa)
    {
        var colunas = mapa.Colunas;
        var descricao = Texto(linha, colunas.DsProduto);
        if (descricao is null || EhLinhaTotal(descricao))
            return null;

        var quantidade = Numero(linha, colunas.QtOfertada);
        var unitario = Numero(linha, colunas.VlUnitario);
        if (!(quantidade > 0) && !(unitario > 0))
            return null;

        // Desconto em reais vira percentual sobre quantidade x unitario, como o portal guarda
        var pcDesconto = Percentual(linha, colunas.PcDesconto, mapa.FlAliquotasEmFracao);
        if (pcDesconto is null && Numero(linha, colunas.VlDesconto) is decimal vlDesconto && vlDesconto > 0 && quantidade > 0 && unitario > 0)
            pcDesconto = Math.Round(vlDesconto / (quantidade.Value * unitario.Value) * 100, 4);

        // Coluna de marcacao ("X" em fabricante/revendedor) nao e marca
        var marca = Texto(linha, colunas.DsMarca);
        if (marca is { Length: <= 1 })
            marca = null;

        // Unidade so vale vinda de uma coluna de texto propria (nao a da quantidade, nem um numero)
        var unidade = colunas.SgUnidade?.Trim() == colunas.QtOfertada?.Trim() ? null : Texto(linha, colunas.SgUnidade);
        if (unidade is not null && linha.Celula(colunas.SgUnidade!.Trim())?.Numero is not null)
            unidade = null;

        // IPI: o que a planilha diz vale; senao, preco "com impostos" quer dizer IPI dentro do preco
        var pcIpi = Percentual(linha, colunas.PcIpi, mapa.FlAliquotasEmFracao);
        var ipiIncluso = mapa.FlIpiIncluso ?? (mapa.FlPrecoComImpostos && pcIpi > 0 ? true : null);

        return new ItemExtraido
        {
            NrLinhaPlanilha = linha.NrLinha,
            DsProduto = descricao,
            QtOfertada = quantidade,
            SgUnidade = unidade,
            VlUnitario = unitario,
            VlTotal = Numero(linha, colunas.VlTotal),
            PcDesconto = pcDesconto,
            DsMarca = marca,
            NrNcm = Texto(linha, colunas.NrNcm),
            NrCodigoCliente = Texto(linha, colunas.NrCodigoCliente),
            NrCodigoFornecedor = Texto(linha, colunas.NrCodigoFornecedor),
            PcIcms = Percentual(linha, colunas.PcIcms, mapa.FlAliquotasEmFracao),
            PcIpi = pcIpi,
            FlIpiIncluso = ipiIncluso,
            PcPis = Percentual(linha, colunas.PcPis, mapa.FlAliquotasEmFracao),
            PcCofins = Percentual(linha, colunas.PcCofins, mapa.FlAliquotasEmFracao)
        };
    }

    // ---------- Associacao da planilha ----------

    /// <summary>
    /// Casa a linha com o item da cotacao quando o codigo do material do cliente e igual ao codigo
    /// interno do item (sem diferenciar maiusculas nem zeros a esquerda). Devolve quantas casou.
    /// </summary>
    private static int AssociarPorCodigo(List<ItemExtraido> linhas, List<RespostaItemModelo> itens)
    {
        var usados = new HashSet<int>();

        foreach (var linha in linhas)
        {
            var codigo = NormalizarCodigo(linha.NrCodigoCliente);
            if (codigo is null)
                continue;

            var item = itens.FirstOrDefault(i => !usados.Contains(i.IdCotacaoItem) && NormalizarCodigo(i.NrCodigoInterno) == codigo);
            if (item is null)
                continue;

            usados.Add(item.IdCotacaoItem);
            linha.IdCotacaoItem = item.IdCotacaoItem;
            linha.CdCorrespondencia = TipoCorrespondencia.Identica;
        }

        return usados.Count;
    }

    /// <summary>
    /// Envia a IA so as linhas sem item e os itens da cotacao ainda sem oferta. Nao chama a IA
    /// quando o codigo ja resolveu tudo ou quando nao ha mais item da cotacao para receber a linha.
    /// </summary>
    private async Task<UsoIa> AssociarPorIaAsync(List<ItemExtraido> linhas, List<RespostaItemModelo> itens, UsoIa uso)
    {
        var pendentes = linhas.Where(l => l.IdCotacaoItem is null).ToList();
        var associados = linhas.Where(l => l.IdCotacaoItem is not null).Select(l => l.IdCotacaoItem!.Value).ToHashSet();
        var semOferta = itens.Where(i => !associados.Contains(i.IdCotacaoItem)).ToList();

        if (pendentes.Count == 0 || semOferta.Count == 0)
            return uso;

        var linhasOrcamento = pendentes.Select(l => new
        {
            NrLinha = l.NrLinhaPlanilha,
            l.DsProduto,
            l.QtOfertada,
            l.SgUnidade,
            l.DsMarca,
            l.NrNcm,
            l.NrCodigoCliente
        });

        var mensagem = string.Format(PromptsIa.MensagemAssociacao,
            SerializarItensCotacao(semOferta),
            JsonSerializer.Serialize(linhasOrcamento, OpcoesMensagem));

        var (json, tokensEntrada, tokensSaida) = await _clienteIa.GerarJsonAsync(
            PromptsIa.InstrucoesAssociacao, mensagem, NomeEsquemaAssociacao, PromptsIa.EsquemaAssociacao);

        // So valem ids de itens que foram enviados; linha repetida pela IA vira pendencia no preenchimento
        var idsValidos = semOferta.Select(i => i.IdCotacaoItem).ToHashSet();

        foreach (var associada in Desserializar<AssociacaoExtraida>(json).Itens)
        {
            var linha = pendentes.FirstOrDefault(l => l.NrLinhaPlanilha == associada.NrLinha);
            if (linha is null)
                continue;

            if (associada.IdCotacaoItem is int id && idsValidos.Contains(id))
            {
                linha.IdCotacaoItem = id;
                linha.CdCorrespondencia = associada.CdCorrespondencia;
            }
            else
            {
                linha.IdsCotacaoItemSugeridos = associada.IdsCotacaoItemSugeridos?.Where(idsValidos.Contains).ToList();
            }
        }

        return uso.Somar(tokensEntrada, tokensSaida);
    }

    // ---------- Apoio da planilha ----------

    private static string? Texto(LinhaLida linha, string? coluna)
    {
        var texto = linha.Celula(coluna?.Trim())?.Texto.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto;
    }

    /// <summary>
    /// Numero da celula; celula de texto ("R$ 1.538,76", "1538.76") e convertida quando possivel.
    /// </summary>
    private static decimal? Numero(LinhaLida linha, string? coluna)
    {
        var celula = linha.Celula(coluna?.Trim());
        if (celula is null)
            return null;

        if (celula.Numero is decimal numero)
            return numero;

        var texto = celula.Texto.Replace("R$", string.Empty).Replace("%", string.Empty).Trim();
        var cultura = texto.Contains(',') ? CulturaBrasil : CultureInfo.InvariantCulture;

        return decimal.TryParse(texto, NumberStyles.Number, cultura, out var convertido) ? convertido : null;
    }

    /// <summary>
    /// Percentual da celula. Celula com formato de porcentagem ou texto com "%" ja vem em percentual;
    /// numero simples e multiplicado por 100 quando o mapa diz que a planilha guarda fracao (0,18 = 18%).
    /// </summary>
    private static decimal? Percentual(LinhaLida linha, string? coluna, bool emFracao)
    {
        var valor = Numero(linha, coluna);
        if (valor is null)
            return null;

        var celula = linha.Celula(coluna?.Trim())!;
        var jaPercentual = celula.FlPercentual || celula.Texto.Contains('%');

        return emFracao && !jaPercentual ? Math.Round(valor.Value * 100, 4) : valor;
    }

    private static bool EhLinhaTotal(string descricao)
    {
        var texto = descricao.TrimStart().ToUpperInvariant();
        return texto.StartsWith("TOTAL") || texto.StartsWith("SUBTOTAL") || texto.StartsWith("SUB-TOTAL");
    }

    private static string? NormalizarCodigo(string? codigo)
    {
        var normalizado = codigo?.Trim().ToUpperInvariant().TrimStart('0');
        return string.IsNullOrEmpty(normalizado) ? null : normalizado;
    }
}
