namespace PortalCompras.Servicos.PreenchimentoInteligente;

/// <summary>
/// Secao "PreenchimentoInteligente" do appsettings. A API segue o padrao da OpenAI (chat/completions),
/// entao trocar de provedor (OpenAI, OpenRouter, DeepSeek...) e so mudar BaseUrl, ApiKey e Modelo.
/// </summary>
public class ConfiguracaoIa
{
    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";
    public string Modelo { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Modelo que le as imagens do PDF digitalizado. Vazio = usa o Modelo, que entao precisa aceitar imagem.
    /// Permite combinar um modelo barato so de texto com outro que enxerga imagem.
    /// </summary>
    public string ModeloImagem { get; set; } = string.Empty;

    /// <summary>
    /// Nulo = nao envia (alguns modelos com raciocinio so aceitam o valor padrao).
    /// </summary>
    public decimal? Temperatura { get; set; }

    public int TempoLimiteSegundos { get; set; } = 180;

    public bool Configurada => !string.IsNullOrWhiteSpace(Modelo) && !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>
    /// Modelo usado quando a mensagem leva imagens.
    /// </summary>
    public string ModeloParaImagem => string.IsNullOrWhiteSpace(ModeloImagem) ? Modelo : ModeloImagem;
}
