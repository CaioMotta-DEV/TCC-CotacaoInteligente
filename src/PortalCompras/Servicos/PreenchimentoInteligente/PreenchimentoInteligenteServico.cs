using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PortalCompras.Dados;
using PortalCompras.Dados.Entidades;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;
using PortalCompras.Utilitarios;

namespace PortalCompras.Servicos.PreenchimentoInteligente;

/// <summary>
/// Preenchimento inteligente: le o orcamento do fornecedor e preenche a resposta dos itens da cotacao.
/// Etapas: leitura (local) -> extracao e associacao (IA) -> normalizacao e preenchimento -> validacao.
/// Cada formato tem a sua leitura num arquivo proprio: PreenchimentoInteligenteServico.Pdf.cs
/// (PDF com texto ou digitalizado) e PreenchimentoInteligenteServico.Planilha.cs (Excel).
/// Nada e gravado aqui: os itens voltam para a janela de resposta, onde o fornecedor revisa e salva.
/// </summary>
public partial class PreenchimentoInteligenteServico
{
    private const string NomeEsquema = "orcamento";

    // Diferenca aceita entre o total impresso e quantidade x valor unitario (arredondamentos)
    private const decimal ToleranciaTotal = 0.02m;

    private const int TamanhoMaximoMarca = 100;

    // Sugestoes de associacao oferecidas ao fornecedor: por linha do orcamento e no total
    private const int MaximoSugestoesPorLinha = 2;
    private const int MaximoSugestoes = 20;

    // Leitura da resposta da IA: nomes em camelCase e enums como texto ("identica", "semanas"...)
    private static readonly JsonSerializerOptions OpcoesResposta = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    // Dados enviados na mensagem: acentos sem escape, para gastar menos tokens
    private static readonly JsonSerializerOptions OpcoesMensagem = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ClienteIa _clienteIa;
    private readonly IDbContextFactory<ContextoPortal> _fabricaContexto;
    private readonly ILogger<PreenchimentoInteligenteServico> _logger;

    public PreenchimentoInteligenteServico(ClienteIa clienteIa, IDbContextFactory<ContextoPortal> fabricaContexto,
        ILogger<PreenchimentoInteligenteServico> logger)
    {
        _clienteIa = clienteIa;
        _fabricaContexto = fabricaContexto;
        _logger = logger;
    }

    /// <summary>
    /// Processa o orcamento e devolve copias dos itens ja preenchidas, com as pendencias encontradas.
    /// </summary>
    public async Task<ResultadoPreenchimento> ProcessarAsync(ArquivoOrcamento arquivo, List<RespostaItemModelo> itens, List<OpcaoCombo> condicoes, List<UnidadeOpcao> unidades)
    {
        var cronometro = Stopwatch.StartNew();

        // 1 e 2. Leitura (sem IA), extracao e associacao (IA, com o esquema como contrato)
        Extracao extracao;
        if (arquivo.EhPdf)
            extracao = await ExtrairPdfAsync(arquivo, itens, condicoes);
        else if (arquivo.EhExcel)
            extracao = await ExtrairPlanilhaAsync(arquivo, itens, condicoes);
        else
            throw new InvalidOperationException(Mensagens.OrcamentoFormatoNaoSuportado);

        var orcamento = extracao.Orcamento;
        var uso = extracao.Uso;

        // 3 a 5. Normalizacao, preenchimento e validacao (sem IA)
        var resultado = Preencher(orcamento, itens, condicoes, unidades);

        cronometro.Stop();
        resultado.NmArquivo = arquivo.NmArquivo;
        resultado.QtTokensEntrada = uso.QtTokensEntrada;
        resultado.QtTokensSaida = uso.QtTokensSaida;
        resultado.Duracao = cronometro.Elapsed;

        // O PDF digitalizado pode ter sido lido por outro modelo (ModeloImagem do appsettings)
        var modelo = extracao.Metodo == MetodoLeitura.ImagemPaginas ? _clienteIa.ModeloImagem : _clienteIa.Modelo;

        _logger.LogInformation(
            "Preenchimento inteligente: {Arquivo} | {Formato} por {Metodo} | modelo {Modelo} | {Paginas} pagina(s)/aba(s) | {Extraidos} item(ns) lido(s), {PorCodigo} associado(s) pelo codigo, {Preenchidos} preenchido(s) | {Chamadas} chamada(s) a IA, tokens {Entrada} entrada / {Saida} saida | {Segundos:N1} s",
            arquivo.NmArquivo, arquivo.DsTipo, extracao.Metodo, modelo, extracao.QtPaginas, orcamento.Itens.Count,
            extracao.QtItensPorCodigo, resultado.QtItensPreenchidos, uso.QtChamadas, uso.QtTokensEntrada, uso.QtTokensSaida,
            cronometro.Elapsed.TotalSeconds);

        await GravarLogAsync(new LogPreenchimento
        {
            NmArquivo = Limitar(arquivo.NmArquivo, 255),
            DsFormato = Limitar(arquivo.DsTipo, 20),
            CdMetodoLeitura = extracao.Metodo,
            NmModelo = Limitar(modelo, 100),
            QtPaginas = extracao.QtPaginas,
            QtItensLidos = orcamento.Itens.Count,
            QtItensPorCodigo = extracao.QtItensPorCodigo,
            QtItensPreenchidos = resultado.QtItensPreenchidos,
            QtChamadasIa = uso.QtChamadas,
            QtTokensEntrada = uso.QtTokensEntrada,
            QtTokensSaida = uso.QtTokensSaida,
            QtSegundos = Math.Round((decimal)cronometro.Elapsed.TotalSeconds, 1)
        });

        return resultado;
    }

    /// <summary>
    /// Tokens cobrados e quantidade de chamadas a IA, somados entre as etapas da extracao.
    /// </summary>
    private sealed record UsoIa(int QtTokensEntrada, int QtTokensSaida, int QtChamadas)
    {
        public static readonly UsoIa Nenhum = new(0, 0, 0);

        public UsoIa Somar(int tokensEntrada, int tokensSaida) =>
            new(QtTokensEntrada + tokensEntrada, QtTokensSaida + tokensSaida, QtChamadas + 1);
    }

    /// <summary>
    /// O que a leitura e a extracao produziram, no mesmo contrato para PDF e planilha.
    /// QtPaginas: paginas do PDF ou abas da planilha que foram lidas.
    /// </summary>
    private sealed record Extracao(OrcamentoExtraido Orcamento, int QtPaginas, MetodoLeitura Metodo, UsoIa Uso, int QtItensPorCodigo = 0);

    /// <summary>
    /// Grava o log da execucao. Falha ao gravar o log nao pode perder o preenchimento ja feito.
    /// </summary>
    private async Task GravarLogAsync(LogPreenchimento log)
    {
        try
        {
            await using var contexto = await _fabricaContexto.CreateDbContextAsync();
            contexto.LogsPreenchimento.Add(log);
            await contexto.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nao foi possivel gravar o log do preenchimento inteligente de {Arquivo}", log.NmArquivo);
        }
    }

    // ---------- 1. Leitura: PreenchimentoInteligenteServico.Pdf.cs e .Planilha.cs ----------

    // ---------- 2. Extracao e associacao ----------

    /// <summary>
    /// A IA recebe o orcamento inteiro e devolve os itens ja associados a cotacao, numa chamada so.
    /// O documento vai como texto (PDF com texto, planilha cujo mapa falhou) ou como imagens das
    /// paginas (PDF digitalizado). Instrucoes e esquema sao os mesmos nos dois casos.
    /// </summary>
    private async Task<(OrcamentoExtraido Orcamento, UsoIa Uso)> ExtrairDocumentoAsync(ArquivoOrcamento arquivo, string texto, int paginas,
        List<RespostaItemModelo> itens, List<OpcaoCombo> condicoes, UsoIa uso, List<byte[]>? imagens = null)
    {
        var mensagem = MontarMensagem(arquivo, texto, paginas, itens, condicoes);
        var (json, tokensEntrada, tokensSaida) = await _clienteIa.GerarJsonAsync(
            PromptsIa.InstrucoesSistema, mensagem, NomeEsquema, PromptsIa.EsquemaOrcamento, imagens);

        return (Desserializar<OrcamentoExtraido>(json), uso.Somar(tokensEntrada, tokensSaida));
    }

    /// <summary>
    /// Mensagem com os dados variaveis: itens da cotacao (candidatos da associacao),
    /// condicoes de pagamento do portal e o texto do orcamento.
    /// </summary>
    private static string MontarMensagem(ArquivoOrcamento arquivo, string texto, int paginas,
        List<RespostaItemModelo> itens, List<OpcaoCombo> condicoes) =>
        string.Format(PromptsIa.MensagemOrcamento,
            SerializarItensCotacao(itens),
            SerializarCondicoes(condicoes),
            arquivo.NmArquivo,
            paginas,
            texto);

    private static string SerializarItensCotacao(IEnumerable<RespostaItemModelo> itens) =>
        JsonSerializer.Serialize(itens.Select(i => new
        {
            i.IdCotacaoItem,
            i.NrSequencia,
            i.NrCodigoInterno,
            i.DsProduto,
            NrNcm = i.NrNcmProduto,
            i.SgUnidade,
            i.QtSolicitada
        }), OpcoesMensagem);

    private static string SerializarCondicoes(IEnumerable<OpcaoCombo> condicoes) =>
        JsonSerializer.Serialize(condicoes.Select(c => new { IdCondicaoPagamento = c.Id, DsCondicao = c.Descricao }), OpcoesMensagem);

    private static T Desserializar<T>(string json) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, OpcoesResposta)
                ?? throw new InvalidOperationException(Mensagens.IaRespostaInvalida);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(Mensagens.IaRespostaInvalida);
        }
    }

    // ---------- 3 e 4. Normalizacao e preenchimento ----------

    private static ResultadoPreenchimento Preencher(OrcamentoExtraido orcamento, List<RespostaItemModelo> itens, List<OpcaoCombo> condicoes, List<UnidadeOpcao> unidades)
    {
        var resultado = new ResultadoPreenchimento { Itens = itens.Select(i => i.Copiar()).ToList() };
        var documento = orcamento.Documento;
        var dataEmissao = LerData(documento.DtEmissao);

        // Dados gerais: so sao usados se forem valores validos no portal
        var dados = new DadosDocumento(
            condicoes.Any(c => c.Id == documento.IdCondicaoPagamento) ? documento.IdCondicaoPagamento : null,
            documento.CdTipoFrete is int frete && Enum.IsDefined(typeof(TipoFrete), frete) ? (TipoFrete?)frete : null,
            documento.VlFrete == 0,
            ConverterPrazo(documento.Prazo, dataEmissao),
            dataEmissao);

        ValidarDocumento(resultado, documento, dados.IdCondicao);

        var itensPreenchidos = new HashSet<int>();
        var naoAssociados = new List<ItemExtraido>();

        foreach (var extraido in orcamento.Itens)
        {
            var item = resultado.Itens.FirstOrDefault(i => i.IdCotacaoItem == extraido.IdCotacaoItem);

            // A IA as vezes troca as linhas ("MARCADOR QUADRO BRANCO" no item "PAPEL CREPOM AZUL"): sem nenhuma
            // palavra em comum e sem o codigo do cliente igual, o item nao e preenchido e vira sugestao a confirmar
            if (item is not null && !MesmoCodigo(extraido, item) && !TemPalavraEmComum(extraido.DsProduto, item.DsProduto))
            {
                extraido.IdsCotacaoItemSugeridos = [item.IdCotacaoItem];
                item = null;
            }

            if (item is null)
            {
                resultado.Pendencias.Add(string.Format(Mensagens.PendenciaItemNaoSolicitado, extraido.DsProduto));
                naoAssociados.Add(extraido);
                continue;
            }

            if (!itensPreenchidos.Add(item.IdCotacaoItem))
            {
                resultado.Pendencias.Add(string.Format(Mensagens.PendenciaItemRepetido, item.NrSequencia, extraido.DsProduto));
                continue;
            }

            Aplicar(item, extraido, dados, unidades);

            foreach (var aviso in ListarAvisos(item, extraido))
                resultado.AdicionarAviso(item.IdCotacaoItem, aviso);
        }

        foreach (var item in resultado.Itens.Where(i => !itensPreenchidos.Contains(i.IdCotacaoItem)))
            resultado.Pendencias.Add(string.Format(Mensagens.PendenciaItemSemOferta, item.NrSequencia, item.DsProduto));

        resultado.Sugestoes = GerarSugestoes(naoAssociados, resultado.Itens, itensPreenchidos, dados, unidades);
        resultado.QtItensPreenchidos = resultado.Itens.Count(i => itensPreenchidos.Contains(i.IdCotacaoItem) && i.VlUnitario > 0);

        return resultado;
    }

    /// <summary>
    /// Valores do documento que valem para todos os itens, ja conferidos contra o portal.
    /// </summary>
    private sealed record DadosDocumento(int? IdCondicao, TipoFrete? TipoFrete, bool FreteZerado, int? Prazo, DateOnly? DtEmissao);

    /// <summary>
    /// Leva para o item os dados gerais do documento e os valores da linha do orcamento.
    /// </summary>
    private static void Aplicar(RespostaItemModelo item, ItemExtraido extraido, DadosDocumento dados, List<UnidadeOpcao> unidades)
    {
        item.IdCondicaoPagamento = dados.IdCondicao ?? item.IdCondicaoPagamento;
        item.CdTipoFrete = dados.TipoFrete ?? item.CdTipoFrete;
        if (dados.FreteZerado)
            item.VlFrete = 0;

        PreencherItem(item, extraido, ConverterPrazo(extraido.Prazo, dados.DtEmissao) ?? dados.Prazo, unidades);
    }

    /// <summary>
    /// Copia os valores lidos para o item, aplicando as regras do portal.
    /// Campo que o orcamento nao informa mantem o valor atual (padrao ou resposta anterior).
    /// </summary>
    private static void PreencherItem(RespostaItemModelo item, ItemExtraido extraido, int? prazo, List<UnidadeOpcao> unidades)
    {
        if (extraido.QtOfertada > 0)
            item.QtOfertada = extraido.QtOfertada;

        // Unidade do orcamento so e usada quando existe no portal; senao mantem a do item
        var unidade = unidades.FirstOrDefault(u =>
            string.Equals(u.SgUnidade, extraido.SgUnidade?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (unidade is not null)
            item.IdUnidadeOfertada = unidade.IdUnidadeMedida;

        if (extraido.VlUnitario > 0)
            item.VlUnitario = extraido.VlUnitario;

        if (!string.IsNullOrWhiteSpace(extraido.DsMarca))
            item.DsMarca = Limitar(extraido.DsMarca.Trim(), TamanhoMaximoMarca);

        // NCM do orcamento so substitui o do produto quando e valido
        if (Formatacao.NcmValido(extraido.NrNcm))
            item.NrNcm = Formatacao.Ncm(extraido.NrNcm);

        if (extraido.CdOrigemMaterial is int origem && Enum.IsDefined(typeof(OrigemMaterial), origem))
            item.CdOrigemMaterial = (OrigemMaterial)origem;

        if (prazo is not null)
            item.QtPrazoEntrega = prazo;

        if (extraido.PcDesconto > 0)
        {
            item.CdTipoDesconto = TipoDesconto.Percentual;
            item.VlDesconto = extraido.PcDesconto;
        }

        // ICMS, PIS e COFINS informados no orcamento ficam como inclusos no preco
        if (extraido.PcIcms is not null)
        {
            item.PcIcms = extraido.PcIcms;
            item.PcBaseIcms = 100;
            item.CdModoIcms = ModoImposto.Incluso;
        }

        if (extraido.PcPis is not null)
        {
            item.PcPis = extraido.PcPis;
            item.CdModoPis = ModoImposto.Incluso;
        }

        if (extraido.PcCofins is not null)
        {
            item.PcCofins = extraido.PcCofins;
            item.CdModoCofins = ModoImposto.Incluso;
        }

        // IPI: 0% = isento; senao incluso quando o documento diz que esta no preco, e nao incluso quando e somado a parte
        if (extraido.PcIpi == 0)
        {
            item.PcIpi = null;
            item.CdModoIpi = ModoImposto.Isento;
        }
        else if (extraido.PcIpi > 0)
        {
            item.PcIpi = extraido.PcIpi;
            item.CdModoIpi = extraido.FlIpiIncluso == true ? ModoImposto.Incluso : ModoImposto.NaoIncluso;
        }
    }

    /// <summary>
    /// Converte o prazo para dias: dias = valor informado (corridos ou uteis), semanas x 7,
    /// data de entrega = dias corridos desde a emissao do orcamento.
    /// </summary>
    private static int? ConverterPrazo(PrazoExtraido? prazo, DateOnly? dataEmissao)
    {
        if (prazo is null)
            return null;

        switch (prazo.CdTipo)
        {
            case TipoPrazo.Dias when prazo.QtValor >= 0:
                return (int)Math.Ceiling(prazo.QtValor.Value);

            case TipoPrazo.Semanas when prazo.QtValor >= 0:
                return (int)Math.Ceiling(prazo.QtValor.Value * 7);

            case TipoPrazo.Data:
                var entrega = LerData(prazo.DtEntrega);
                return entrega is not null && dataEmissao is not null && entrega >= dataEmissao
                    ? entrega.Value.DayNumber - dataEmissao.Value.DayNumber
                    : null;

            default:
                return null;
        }
    }

    // ---------- Sugestoes de associacao ----------

    /// <summary>
    /// Monta as associacoes possiveis entre as linhas do orcamento que ficaram sem item da cotacao
    /// e os itens que ficaram sem oferta. A semelhanca entre os dois lados foi avaliada pela IA na
    /// mesma chamada; aqui so entram as sugestoes que continuam validas depois do preenchimento.
    /// O item ja vai preenchido, mas so chega a resposta se o fornecedor aceitar a sugestao.
    /// </summary>
    private static List<SugestaoAssociacao> GerarSugestoes(List<ItemExtraido> naoAssociados,
        List<RespostaItemModelo> itens, HashSet<int> itensPreenchidos, DadosDocumento dados, List<UnidadeOpcao> unidades)
    {
        var sugestoes = new List<SugestaoAssociacao>();

        for (var linha = 0; linha < naoAssociados.Count && sugestoes.Count < MaximoSugestoes; linha++)
        {
            var extraido = naoAssociados[linha];
            if (extraido.IdsCotacaoItemSugeridos is not { Count: > 0 } sugeridos)
                continue;

            var qtDaLinha = 0;

            foreach (var idCotacaoItem in sugeridos.Distinct())
            {
                if (qtDaLinha == MaximoSugestoesPorLinha || sugestoes.Count == MaximoSugestoes)
                    break;

                // O item precisa existir na cotacao e continuar sem oferta
                var item = itens.FirstOrDefault(i => i.IdCotacaoItem == idCotacaoItem);
                if (item is null || itensPreenchidos.Contains(idCotacaoItem))
                    continue;

                var preenchido = item.Copiar();
                Aplicar(preenchido, extraido, dados, unidades);

                sugestoes.Add(new SugestaoAssociacao
                {
                    NrLinha = linha,
                    IdCotacaoItem = idCotacaoItem,
                    DsProdutoOrcamento = extraido.DsProduto,
                    QtOrcamento = extraido.QtOfertada,
                    SgUnidadeOrcamento = extraido.SgUnidade,
                    VlUnitarioOrcamento = extraido.VlUnitario,
                    NrPagina = extraido.NrPagina,
                    NrLinhaPlanilha = extraido.NrLinhaPlanilha,
                    Item = preenchido,
                    Avisos = [string.Format(Mensagens.AvisoAssociacaoSugerida, extraido.DsProduto),
                              .. ListarAvisos(preenchido, extraido)],
                    PendenciasResolvidas =
                    [
                        string.Format(Mensagens.PendenciaItemSemOferta, item.NrSequencia, item.DsProduto),
                        string.Format(Mensagens.PendenciaItemNaoSolicitado, extraido.DsProduto)
                    ]
                });

                qtDaLinha++;
            }
        }

        return sugestoes;
    }

    // ---------- 5. Validacao ----------

    private static void ValidarDocumento(ResultadoPreenchimento resultado, DocumentoExtraido documento, int? idCondicao)
    {
        if (idCondicao is null)
        {
            resultado.Pendencias.Add(string.IsNullOrWhiteSpace(documento.DsCondicaoPagamento)
                ? Mensagens.PendenciaCondicaoAusente
                : string.Format(Mensagens.PendenciaCondicaoNaoIdentificada, documento.DsCondicaoPagamento));
        }

        if (documento.VlFrete > 0)
            resultado.Pendencias.Add(string.Format(Mensagens.PendenciaFreteInformado, documento.VlFrete));
    }

    /// <summary>
    /// Avisos do item: correspondencia a confirmar, divergencias escritas no documento,
    /// conta que nao fecha e campos obrigatorios que o orcamento nao trouxe.
    /// </summary>
    private static List<string> ListarAvisos(RespostaItemModelo item, ItemExtraido extraido)
    {
        var avisos = new List<string>();

        if (extraido.CdCorrespondencia == TipoCorrespondencia.Equivalente)
            avisos.Add(string.Format(Mensagens.AvisoCorrespondenciaEquivalente, extraido.DsProduto));
        else if (extraido.CdCorrespondencia == TipoCorrespondencia.Duvidosa)
            avisos.Add(string.Format(Mensagens.AvisoCorrespondenciaDuvidosa, extraido.DsProduto));

        if (!string.IsNullOrWhiteSpace(extraido.DsObservacao))
            avisos.Add(string.Format(Mensagens.AvisoObservacaoOrcamento, extraido.DsObservacao));

        if (extraido.QtOfertada is decimal quantidade && quantidade != item.QtSolicitada)
            avisos.Add(string.Format(Mensagens.AvisoQuantidadeDiferente,
                quantidade, extraido.SgUnidade, item.QtSolicitada, item.SgUnidade));

        // Consistencia aritmetica: quantidade x unitario (menos o desconto) = total impresso
        if (extraido.QtOfertada is decimal qtd && extraido.VlUnitario is decimal unitario && extraido.VlTotal is decimal total)
        {
            var esperado = Math.Round(qtd * unitario * (1 - (extraido.PcDesconto ?? 0) / 100), 2);
            if (Math.Abs(esperado - total) > ToleranciaTotal)
                avisos.Add(string.Format(Mensagens.AvisoTotalDivergente, total, esperado));
        }

        if (!(extraido.VlUnitario > 0))
        {
            avisos.Add(Mensagens.AvisoSemValorUnitario);
            return avisos;
        }

        var ausentes = RespostaServico.ListarCamposObrigatoriosAusentes(item);
        if (ausentes.Count > 0)
            avisos.Add(string.Format(Mensagens.AvisoCamposAusentes, string.Join(", ", ausentes)));

        return avisos;
    }

    // ---------- Apoio ----------

    // Palavras que aparecem em descricoes de tipos diferentes e nao provam que e o mesmo produto
    private static readonly HashSet<string> PalavrasComuns = ["COM", "SEM", "PARA", "PCT", "CXS"];

    private static bool MesmoCodigo(ItemExtraido extraido, RespostaItemModelo item) =>
        NormalizarCodigo(extraido.NrCodigoCliente) is string codigo && codigo == NormalizarCodigo(item.NrCodigoInterno);

    /// <summary>
    /// Ha ao menos uma palavra (3 ou mais caracteres, com letra) em comum, sem diferenciar acento nem maiusculas.
    /// No gabarito do corpus, so 19 de 4.597 associacoes corretas nao tem palavra em comum (marca no lugar do tipo).
    /// </summary>
    private static bool TemPalavraEmComum(string? descricaoA, string? descricaoB)
    {
        static HashSet<string> Palavras(string? texto)
        {
            var semAcento = new string((texto ?? string.Empty).ToUpperInvariant().Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());

            return Regex.Split(semAcento, "[^A-Z0-9]+")
                .Where(p => p.Length >= 3 && p.Any(char.IsLetter) && !PalavrasComuns.Contains(p))
                .ToHashSet();
        }

        return Palavras(descricaoA).Overlaps(Palavras(descricaoB));
    }

    private static DateOnly? LerData(string? texto) =>
        DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data) ? data : null;

    private static string Limitar(string texto, int tamanho) => texto.Length <= tamanho ? texto : texto[..tamanho];
}
