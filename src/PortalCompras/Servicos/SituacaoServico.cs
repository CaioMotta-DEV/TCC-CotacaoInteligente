using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;

namespace PortalCompras.Servicos;

/// <summary>
/// Regras de situacao:
///  - Cotacao "Em andamento" ao ser criada/enviada aos fornecedores;
///  - Cotacao "Em analise" quando todos os fornecedores retornaram ou o prazo de encerramento acabou.
/// </summary>
public class SituacaoServico : ServicoBase
{
    public SituacaoServico(IDbContextFactory<ContextoPortal> fabricaContexto, GerenciadorConsultas consultas)
        : base(fabricaContexto, consultas)
    {
    }

    protected override string Modulo => "Situacao";

    /// <summary>
    /// Move para "Em analise" as cotacoes com prazo vencido.
    /// </summary>
    public Task AtualizarCotacoesVencidasAsync() =>
        ExecutarAsync(Modulo, "AtualizarCotacoesVencidas",
            Parametro("dt_atual", DateTime.Now, NpgsqlDbType.Timestamp));

    /// <summary>
    /// Recalcula a participacao de cada fornecedor e, em seguida, a situacao da cotacao.
    /// Deve ser chamado sempre que itens, fornecedores ou respostas mudarem.
    /// </summary>
    public async Task RecalcularAsync(int idCotacao)
    {
        await ExecutarAsync(Modulo, "AtualizarParticipacoes",
            Parametro("id_cotacao", idCotacao, NpgsqlDbType.Integer),
            Parametro("dt_atual", DateTime.Now, NpgsqlDbType.Timestamp));

        await ExecutarAsync(Modulo, "RecalcularSituacaoCotacao",
            Parametro("id_cotacao", idCotacao, NpgsqlDbType.Integer),
            Parametro("dt_atual", DateTime.Now, NpgsqlDbType.Timestamp));
    }
}
