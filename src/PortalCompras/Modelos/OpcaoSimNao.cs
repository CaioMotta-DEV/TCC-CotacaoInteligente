namespace PortalCompras.Modelos;

/// <summary>
/// Item de combo Sim/Nao para campos booleanos (ex.: ICMS S.T.).
/// </summary>
public class OpcaoSimNao
{
    public bool Valor { get; init; }
    public string Descricao { get; init; } = string.Empty;

    public static List<OpcaoSimNao> Listar() =>
    [
        new() { Valor = false, Descricao = "Não" },
        new() { Valor = true, Descricao = "Sim" }
    ];
}
