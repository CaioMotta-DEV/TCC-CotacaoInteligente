namespace PortalCompras.Utilitarios;

public static class Formatacao
{
    /// <summary>
    /// Formata o numero da cotacao no padrao 0001/26.
    /// </summary>
    public static string NumeroCotacao(int numero, int ano) => $"{numero:0000}/{ano % 100:00}";

    /// <summary>
    /// NCM com 8 digitos, com ou sem pontos (8471.60.59 ou 84716059).
    /// </summary>
    public static bool NcmValido(string? ncm)
    {
        if (string.IsNullOrWhiteSpace(ncm))
            return false;

        var digitos = ncm.Replace(".", string.Empty).Trim();
        return digitos.Length == 8 && digitos.All(char.IsDigit);
    }

    /// <summary>
    /// Padroniza o NCM no formato 0000.00.00.
    /// </summary>
    public static string? Ncm(string? ncm)
    {
        if (string.IsNullOrWhiteSpace(ncm))
            return null;

        var digitos = ncm.Replace(".", string.Empty).Trim();
        return digitos.Length == 8 ? $"{digitos[..4]}.{digitos[4..6]}.{digitos[6..]}" : ncm.Trim();
    }
}
