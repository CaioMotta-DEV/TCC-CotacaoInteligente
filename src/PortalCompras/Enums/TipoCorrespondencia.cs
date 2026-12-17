namespace PortalCompras.Enums;

/// <summary>
/// Como a IA classificou a ligacao entre o item do orcamento e o item da cotacao.
/// Identica: mesmo produto. Equivalente: produto diferente ofertado no lugar do solicitado.
/// Duvidosa: mais de um candidato ou descricao insuficiente.
/// </summary>
public enum TipoCorrespondencia
{
    Identica = 1,
    Equivalente = 2,
    Duvidosa = 3
}
