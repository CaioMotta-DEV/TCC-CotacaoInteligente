using PortalCompras.Modelos;
using PortalCompras.Resources;

namespace PortalCompras.Utilitarios;

public static class EnumExtensoes
{
    /// <summary>
    /// Busca a descricao do enum no resource Enumeradores.resx (chave: NomeDoEnum_Valor).
    /// </summary>
    public static string ObterDescricao(this Enum valor)
    {
        var chave = $"{valor.GetType().Name}_{valor}";
        return Enumeradores.ResourceManager.GetString(chave) ?? valor.ToString();
    }

    /// <summary>
    /// Lista os valores do enum com suas descricoes, para uso em combos.
    /// </summary>
    public static List<OpcaoEnum<TEnum>> ListarOpcoes<TEnum>() where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>()
            .Select(valor => new OpcaoEnum<TEnum> { Valor = valor, Descricao = valor.ObterDescricao() })
            .ToList();
}
