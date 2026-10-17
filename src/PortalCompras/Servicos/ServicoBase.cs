using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;

namespace PortalCompras.Servicos;

/// <summary>
/// Base dos servicos: executa as consultas dos arquivos XML pelo Entity Framework
/// e oferece o contexto para gravacoes.
/// </summary>
public abstract class ServicoBase
{
    private readonly IDbContextFactory<ContextoPortal> _fabricaContexto;
    private readonly GerenciadorConsultas _consultas;

    protected ServicoBase(IDbContextFactory<ContextoPortal> fabricaContexto, GerenciadorConsultas consultas)
    {
        _fabricaContexto = fabricaContexto;
        _consultas = consultas;
    }

    /// <summary>
    /// Nome do arquivo XML (sem extensao) com as consultas do servico.
    /// </summary>
    protected abstract string Modulo { get; }

    protected Task<ContextoPortal> CriarContextoAsync() => _fabricaContexto.CreateDbContextAsync();

    /// <summary>
    /// Executa uma consulta do XML e mapeia cada coluna para a propriedade de mesmo nome em T.
    /// </summary>
    protected Task<List<T>> ConsultarAsync<T>(string nomeConsulta, params NpgsqlParameter[] parametros) =>
        ConsultarAsync<T>(Modulo, nomeConsulta, parametros);

    protected async Task<List<T>> ConsultarAsync<T>(string modulo, string nomeConsulta, params NpgsqlParameter[] parametros)
    {
        var sql = _consultas.Obter(modulo, nomeConsulta);

        await using var contexto = await CriarContextoAsync();
        return await contexto.Database.SqlQueryRaw<T>(sql, parametros).ToListAsync();
    }

    protected async Task<T?> ConsultarPrimeiroAsync<T>(string nomeConsulta, params NpgsqlParameter[] parametros)
    {
        var resultado = await ConsultarAsync<T>(nomeConsulta, parametros);
        return resultado.FirstOrDefault();
    }

    /// <summary>
    /// Executa um comando do XML (UPDATE/DELETE) e retorna a quantidade de linhas afetadas.
    /// </summary>
    protected async Task<int> ExecutarAsync(string modulo, string nomeConsulta, params NpgsqlParameter[] parametros)
    {
        var sql = _consultas.Obter(modulo, nomeConsulta);

        await using var contexto = await CriarContextoAsync();
        return await contexto.Database.ExecuteSqlRawAsync(sql, parametros);
    }

    /// <summary>
    /// Cria um parametro tipado. O tipo e obrigatorio para o PostgreSQL aceitar valores nulos
    /// em filtros opcionais, como "@parametro IS NULL".
    /// </summary>
    protected static NpgsqlParameter Parametro(string nome, object? valor, NpgsqlDbType tipo) =>
        new(nome, tipo) { Value = valor ?? DBNull.Value };
}
