using System.Xml.Linq;

namespace PortalCompras.Dados.Consultas;

/// <summary>
/// Carrega as consultas SQL dos arquivos XML desta pasta (Dados/Consultas/*.xml).
/// Cada arquivo representa um modulo e cada tag &lt;consulta nome="..."&gt; uma query.
/// A chave de acesso e "Modulo.NomeDaConsulta", ex.: "Cotacao.ListarCotacoes".
/// </summary>
public class GerenciadorConsultas
{
    private readonly Dictionary<string, string> _consultas = new(StringComparer.OrdinalIgnoreCase);

    public GerenciadorConsultas()
    {
        CarregarConsultas(Path.Combine(AppContext.BaseDirectory, "Dados", "Consultas"));
    }

    /// <summary>
    /// Retorna o SQL de uma consulta do modulo informado.
    /// </summary>
    public string Obter(string modulo, string nomeConsulta)
    {
        var chave = $"{modulo}.{nomeConsulta}";

        if (!_consultas.TryGetValue(chave, out var sql))
            throw new KeyNotFoundException($"Consulta '{chave}' nao encontrada nos arquivos XML de Dados/Consultas.");

        return sql;
    }

    private void CarregarConsultas(string pasta)
    {
        if (!Directory.Exists(pasta))
            throw new DirectoryNotFoundException($"Pasta de consultas nao encontrada: {pasta}");

        foreach (var arquivo in Directory.GetFiles(pasta, "*.xml"))
        {
            var modulo = Path.GetFileNameWithoutExtension(arquivo);
            var documento = XDocument.Load(arquivo);

            foreach (var consulta in documento.Root!.Elements("consulta"))
            {
                var nome = consulta.Attribute("nome")?.Value
                    ?? throw new InvalidOperationException($"Consulta sem atributo 'nome' no arquivo {arquivo}.");

                _consultas[$"{modulo}.{nome}"] = consulta.Value.Trim();
            }
        }
    }
}
