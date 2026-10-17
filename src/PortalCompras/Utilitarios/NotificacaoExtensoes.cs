using DevExpress.Blazor;
using PortalCompras.Resources;

namespace PortalCompras.Utilitarios;

/// <summary>
/// Atalhos para exibir as notificacoes (toasts) do DevExpress.
/// </summary>
public static class NotificacaoExtensoes
{
    public static void Sucesso(this IToastNotificationService notificacao, string texto) =>
        notificacao.ShowToast(new ToastOptions
        {
            Title = "Sucesso",
            Text = texto,
            RenderStyle = ToastRenderStyle.Success
        });

    public static void Erro(this IToastNotificationService notificacao, Exception excecao) =>
        notificacao.ShowToast(new ToastOptions
        {
            Title = "Erro",
            Text = MensagemErro(excecao),
            RenderStyle = ToastRenderStyle.Danger,
            DisplayTime = TimeSpan.FromSeconds(8)
        });

    /// <summary>
    /// Mensagem da excecao mais interna (o EF encapsula o erro real do PostgreSQL).
    /// </summary>
    public static string MensagemErro(Exception excecao) =>
        string.Format(Mensagens.ErroOperacao, excecao.GetBaseException().Message);
}
