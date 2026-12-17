namespace PortalCompras.Enums;

/// <summary>
/// Modalidade do frete da resposta (coluna tb_cotacao_resposta.cd_tipo_frete).
/// </summary>
public enum TipoFrete
{
    Cif = 1,
    Fob = 2,
    Terceiros = 3,
    SemFrete = 4
}
