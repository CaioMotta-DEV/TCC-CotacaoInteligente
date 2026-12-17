namespace PortalCompras.Enums;

/// <summary>
/// Como o orcamento foi lido no Preenchimento inteligente, gravado no log para o experimento.
/// TextoCompleto: o texto inteiro vai para a IA, que extrai os itens (PDF, ou planilha cujo mapa falhou).
/// MapaColunas: a IA so devolve o mapa das colunas e o codigo le os valores das celulas.
/// ImagemPaginas: PDF digitalizado; cada pagina vai como imagem e a IA le e extrai os itens.
/// </summary>
public enum MetodoLeitura
{
    TextoCompleto = 1,
    MapaColunas = 2,
    ImagemPaginas = 3
}
