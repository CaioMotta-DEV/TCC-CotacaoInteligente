namespace PortalCompras.Enums;

/// <summary>
/// Como o imposto se relaciona com o valor unitario informado (colunas cd_modo_* da resposta).
/// Incluso: ja esta no valor unitario. NaoIncluso: sera acrescentado ao total. Isento: nao incide.
/// </summary>
public enum ModoImposto
{
    Incluso = 1,
    NaoIncluso = 2,
    Isento = 3
}
