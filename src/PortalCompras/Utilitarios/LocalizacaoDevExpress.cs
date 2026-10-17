using DevExpress.Blazor.Localization;
using PortalCompras.Resources;

namespace PortalCompras.Utilitarios;

/// <summary>
/// Traduz os textos internos dos componentes DevExpress usando o resource DevExpressPtBr.resx.
/// Chaves nao traduzidas continuam com o texto padrao (ingles).
/// </summary>
public class LocalizacaoDevExpress : DxLocalizationService, IDxLocalizationService
{
    private const string PrefixoChave = "DxBlazorStringId.";

    // O DevExpress envia a chave com prefixo (ex.: "DxBlazorStringId.Grid_EmptyDataRow")
    string? IDxLocalizationService.GetString(string chave) =>
        DevExpressPtBr.ResourceManager.GetString(chave.Replace(PrefixoChave, string.Empty))
        ?? base.GetString(chave);
}
