namespace PortalCompras.Enums;

/// <summary>
/// Origem da mercadoria (tabela A do CST do ICMS). Coluna tb_cotacao_resposta.cd_origem_material.
/// </summary>
public enum OrigemMaterial
{
    Nacional = 0,
    EstrangeiraImportacaoDireta = 1,
    EstrangeiraMercadoInterno = 2,
    NacionalImportacaoEntre40e70 = 3,
    NacionalProcessoProdutivoBasico = 4,
    NacionalImportacaoAte40 = 5,
    EstrangeiraImportacaoDiretaSemSimilar = 6,
    EstrangeiraMercadoInternoSemSimilar = 7,
    NacionalImportacaoAcima70 = 8
}
