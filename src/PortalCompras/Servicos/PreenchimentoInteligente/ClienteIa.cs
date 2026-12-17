using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PortalCompras.Resources;

namespace PortalCompras.Servicos.PreenchimentoInteligente;

/// <summary>
/// Chamada a IA pelo endpoint chat/completions (padrao OpenAI, aceito tambem pelo OpenRouter).
/// Usa "structured outputs": o esquema JSON enviado e o contrato que o modelo e obrigado a seguir.
/// </summary>
public class ClienteIa
{
    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly ConfiguracaoIa _configuracao;

    public ClienteIa(HttpClient http, IOptions<ConfiguracaoIa> configuracao)
    {
        _http = http;
        _configuracao = configuracao.Value;

        // A barra final faz o "chat/completions" ser somado ao caminho da BaseUrl (ex.: .../v1/chat/completions)
        _http.BaseAddress = new Uri(_configuracao.BaseUrl.TrimEnd('/') + "/");
        _http.Timeout = TimeSpan.FromSeconds(_configuracao.TempoLimiteSegundos);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _configuracao.ApiKey);
    }

    public string Modelo => _configuracao.Modelo;

    /// <summary>
    /// Modelo das chamadas com imagem (PDF digitalizado).
    /// </summary>
    public string ModeloImagem => _configuracao.ModeloParaImagem;

    /// <summary>
    /// Envia as instrucoes (fixas) e a mensagem (dados variaveis) e devolve o JSON gerado
    /// com a quantidade de tokens de entrada e de saida cobrados.
    /// Com imagens (paginas do PDF digitalizado), elas vao junto da mensagem e o modelo e o ModeloImagem.
    /// </summary>
    public async Task<(string Json, int QtTokensEntrada, int QtTokensSaida)> GerarJsonAsync(
        string instrucoes, string mensagem, string nomeEsquema, string esquemaJson, IReadOnlyList<byte[]>? imagens = null)
    {
        if (!_configuracao.Configurada)
            throw new InvalidOperationException(Mensagens.IaNaoConfigurada);

        var comImagens = imagens is { Count: > 0 };

        var requisicao = new
        {
            model = comImagens ? _configuracao.ModeloParaImagem : _configuracao.Modelo,
            messages = new object[]
            {
                new { role = "system", content = instrucoes },
                new { role = "user", content = comImagens ? MontarConteudo(mensagem, imagens!) : (object)mensagem }
            },
            temperature = _configuracao.Temperatura,
            response_format = new
            {
                type = "json_schema",
                json_schema = new { name = nomeEsquema, strict = true, schema = JsonNode.Parse(esquemaJson) }
            }
        };

        HttpResponseMessage resposta;
        try
        {
            resposta = await _http.PostAsJsonAsync("chat/completions", requisicao, OpcoesJson);
        }
        catch (TaskCanceledException)
        {
            throw new InvalidOperationException(string.Format(Mensagens.IaTempoEsgotado, _configuracao.TempoLimiteSegundos));
        }

        using (resposta)
        {
            var corpo = await resposta.Content.ReadAsStringAsync();

            if (!resposta.IsSuccessStatusCode)
                throw new InvalidOperationException(string.Format(Mensagens.IaErroChamada, (int)resposta.StatusCode, MensagemDeErro(corpo)));

            return LerResposta(corpo);
        }
    }

    /// <summary>
    /// Mensagem com imagens: o conteudo vira uma lista com o texto primeiro e depois uma imagem
    /// por pagina, na ordem do documento. A imagem vai embutida (base64), sem link externo.
    /// "detail: high" pede a leitura em resolucao alta, necessaria para os numeros pequenos de um orcamento.
    /// </summary>
    private static object[] MontarConteudo(string mensagem, IReadOnlyList<byte[]> imagens) =>
    [
        new { type = "text", text = mensagem },
        .. imagens.Select(imagem => new
        {
            type = "image_url",
            image_url = new { url = "data:image/jpeg;base64," + Convert.ToBase64String(imagem), detail = "high" }
        })
    ];

    private static (string Json, int QtTokensEntrada, int QtTokensSaida) LerResposta(string corpo)
    {
        JsonDocument documento;
        try
        {
            documento = JsonDocument.Parse(corpo);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(Mensagens.IaRespostaInvalida);
        }

        using (documento)
        {
            var raiz = documento.RootElement;

            // Alguns provedores (ex.: OpenRouter) devolvem HTTP 200 com { "error": ... } no lugar de "choices"
            if (!raiz.TryGetProperty("choices", out var escolhas) || escolhas.ValueKind != JsonValueKind.Array || escolhas.GetArrayLength() == 0)
                throw new InvalidOperationException(string.Format(Mensagens.IaSemResposta, MensagemDeErro(corpo)));

            var escolha = escolhas[0];
            var mensagem = escolha.GetProperty("message");

            // O modelo pode se recusar a responder (campo "refusal") em vez de seguir o esquema
            if (mensagem.TryGetProperty("refusal", out var recusa) && recusa.ValueKind == JsonValueKind.String)
                throw new InvalidOperationException(string.Format(Mensagens.IaRecusou, recusa.GetString()));

            // "length" = a resposta foi cortada pelo limite de tokens, e o JSON viria incompleto
            if (escolha.TryGetProperty("finish_reason", out var motivo) && motivo.ValueKind == JsonValueKind.String && motivo.GetString() == "length")
                throw new InvalidOperationException(Mensagens.IaRespostaIncompleta);

            var json = mensagem.TryGetProperty("content", out var conteudo) && conteudo.ValueKind == JsonValueKind.String
                ? conteudo.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException(Mensagens.IaRespostaInvalida);

            var tokensEntrada = 0;
            var tokensSaida = 0;
            if (raiz.TryGetProperty("usage", out var uso) && uso.ValueKind == JsonValueKind.Object)
            {
                tokensEntrada = uso.TryGetProperty("prompt_tokens", out var entrada) ? entrada.GetInt32() : 0;
                tokensSaida = uso.TryGetProperty("completion_tokens", out var saida) ? saida.GetInt32() : 0;
            }

            return (json, tokensEntrada, tokensSaida);
        }
    }

    /// <summary>
    /// Os provedores devolvem o erro como { "error": { "message": "..." } }.
    /// </summary>
    private static string MensagemDeErro(string corpo)
    {
        try
        {
            using var documento = JsonDocument.Parse(corpo);
            if (documento.RootElement.ValueKind == JsonValueKind.Object &&
                documento.RootElement.TryGetProperty("error", out var erro) &&
                erro.ValueKind == JsonValueKind.Object &&
                erro.TryGetProperty("message", out var mensagem))
                return mensagem.GetString() ?? corpo;
        }
        catch (JsonException)
        {
            // Corpo nao e JSON: devolve o texto como veio
        }

        return corpo;
    }
}
