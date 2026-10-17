namespace PortalCompras.Modelos;

/// <summary>
/// Item de combo para valores de enum (ex.: filtro de situacao).
/// Valor e anulavel para permitir a opcao "Todas".
/// </summary>
public class OpcaoEnum<TEnum> where TEnum : struct, Enum
{
    public TEnum? Valor { get; set; }
    public string Descricao { get; set; } = string.Empty;
}
