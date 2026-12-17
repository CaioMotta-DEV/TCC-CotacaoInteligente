using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using PortalCompras.Dados;
using PortalCompras.Dados.Consultas;
using PortalCompras.Dados.Entidades;
using PortalCompras.Enums;
using PortalCompras.Modelos;
using PortalCompras.Resources;

namespace PortalCompras.Servicos;

/// <summary>
/// Anexos do item da cotacao (enviados pela empresa) e da proposta do fornecedor para o item.
/// Os arquivos ficam no banco (coluna bl_conteudo).
/// </summary>
public class AnexoServico : ServicoBase
{
    public const long TamanhoMaximoBytes = 10 * 1024 * 1024;

    public static readonly string[] ExtensoesPermitidas =
        [".pdf", ".xls", ".xlsx", ".doc", ".docx", ".csv", ".txt", ".png", ".jpg", ".jpeg"];

    public AnexoServico(IDbContextFactory<ContextoPortal> fabricaContexto, GerenciadorConsultas consultas)
        : base(fabricaContexto, consultas)
    {
    }

    protected override string Modulo => "Anexo";

    public Task<List<AnexoModelo>> ListarAsync(TipoAnexo tipo, int idCotacaoItem, int? idCotacaoFornecedor) =>
        tipo == TipoAnexo.ItemCotacao
            ? ConsultarAsync<AnexoModelo>("ListarAnexosItem",
                Parametro("id_cotacao_item", idCotacaoItem, NpgsqlDbType.Integer))
            : ConsultarAsync<AnexoModelo>("ListarAnexosProposta",
                Parametro("id_cotacao_fornecedor", idCotacaoFornecedor, NpgsqlDbType.Integer),
                Parametro("id_cotacao_item", idCotacaoItem, NpgsqlDbType.Integer));

    /// <summary>
    /// Valida nome e tamanho do arquivo antes da leitura. Retorna a mensagem de erro ou null.
    /// </summary>
    public static string? ValidarArquivo(string nomeArquivo, long tamanho)
    {
        var extensao = Path.GetExtension(nomeArquivo).ToLowerInvariant();

        if (!ExtensoesPermitidas.Contains(extensao))
            return string.Format(Mensagens.AnexoTipoNaoPermitido, nomeArquivo, string.Join(", ", ExtensoesPermitidas));

        if (tamanho > TamanhoMaximoBytes)
            return string.Format(Mensagens.AnexoMuitoGrande, nomeArquivo, TamanhoMaximoBytes / (1024 * 1024));

        return null;
    }

    public async Task IncluirAsync(TipoAnexo tipo, int idCotacaoItem, int? idCotacaoFornecedor,
        string nomeArquivo, string tipoConteudo, byte[] conteudo)
    {
        var erro = ValidarArquivo(nomeArquivo, conteudo.Length);
        if (erro is not null)
            throw new InvalidOperationException(erro);

        var nome = Path.GetFileName(nomeArquivo);
        var tipoMime = string.IsNullOrWhiteSpace(tipoConteudo) ? "application/octet-stream" : tipoConteudo;

        await using var contexto = await CriarContextoAsync();

        if (tipo == TipoAnexo.ItemCotacao)
        {
            contexto.CotacaoItemAnexos.Add(new CotacaoItemAnexo
            {
                IdCotacaoItem = idCotacaoItem,
                NmArquivo = nome,
                DsTipoConteudo = tipoMime,
                QtBytes = conteudo.Length,
                BlConteudo = conteudo
            });
        }
        else
        {
            contexto.CotacaoRespostaAnexos.Add(new CotacaoRespostaAnexo
            {
                IdCotacaoFornecedor = idCotacaoFornecedor ?? throw new ArgumentNullException(nameof(idCotacaoFornecedor)),
                IdCotacaoItem = idCotacaoItem,
                NmArquivo = nome,
                DsTipoConteudo = tipoMime,
                QtBytes = conteudo.Length,
                BlConteudo = conteudo
            });
        }

        await contexto.SaveChangesAsync();
    }

    public async Task ExcluirAsync(TipoAnexo tipo, int idAnexo)
    {
        await using var contexto = await CriarContextoAsync();

        if (tipo == TipoAnexo.ItemCotacao)
            await contexto.CotacaoItemAnexos.Where(a => a.IdCotacaoItemAnexo == idAnexo).ExecuteDeleteAsync();
        else
            await contexto.CotacaoRespostaAnexos.Where(a => a.IdCotacaoRespostaAnexo == idAnexo).ExecuteDeleteAsync();
    }

    /// <summary>
    /// Arquivo para download (nome, tipo de conteudo e bytes). Nulo quando nao existe.
    /// </summary>
    public async Task<(string Nome, string TipoConteudo, byte[] Conteudo)?> ObterArquivoAsync(TipoAnexo tipo, int idAnexo)
    {
        await using var contexto = await CriarContextoAsync();

        if (tipo == TipoAnexo.ItemCotacao)
        {
            var anexo = await contexto.CotacaoItemAnexos.AsNoTracking().FirstOrDefaultAsync(a => a.IdCotacaoItemAnexo == idAnexo);
            return anexo is null ? null : (anexo.NmArquivo, anexo.DsTipoConteudo, anexo.BlConteudo);
        }

        var anexoProposta = await contexto.CotacaoRespostaAnexos.AsNoTracking().FirstOrDefaultAsync(a => a.IdCotacaoRespostaAnexo == idAnexo);
        return anexoProposta is null ? null : (anexoProposta.NmArquivo, anexoProposta.DsTipoConteudo, anexoProposta.BlConteudo);
    }
}
