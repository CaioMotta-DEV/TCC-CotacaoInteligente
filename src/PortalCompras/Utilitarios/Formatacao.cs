namespace PortalCompras.Utilitarios;

public static class Formatacao
{
    /// <summary>
    /// Formata o numero da cotacao no padrao 0001/26.
    /// </summary>
    public static string NumeroCotacao(int numero, int ano) => $"{numero:0000}/{ano % 100:00}";
}
