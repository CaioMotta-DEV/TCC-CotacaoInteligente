using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PortalCompras.Enums;

namespace PortalCompras.Dados.Entidades;

/// <summary>
/// Registro de cada execucao do Preenchimento inteligente (arquivo, como foi lido, modelo, itens, tokens e tempo).
/// </summary>
[Table("tb_log_preenchimento")]
public class LogPreenchimento
{
    [Key]
    [Column("id_log_preenchimento")]
    public int IdLogPreenchimento { get; set; }

    [Column("nm_arquivo")]
    public string NmArquivo { get; set; } = string.Empty;

    [Column("ds_formato")]
    public string DsFormato { get; set; } = string.Empty;

    [Column("cd_metodo_leitura")]
    public MetodoLeitura CdMetodoLeitura { get; set; }

    [Column("nm_modelo")]
    public string NmModelo { get; set; } = string.Empty;

    /// <summary>
    /// Paginas do PDF ou abas da planilha que foram lidas.
    /// </summary>
    [Column("qt_paginas")]
    public int QtPaginas { get; set; }

    [Column("qt_itens_lidos")]
    public int QtItensLidos { get; set; }

    /// <summary>
    /// Linhas da planilha associadas pelo codigo do material, sem IA.
    /// </summary>
    [Column("qt_itens_por_codigo")]
    public int QtItensPorCodigo { get; set; }

    [Column("qt_itens_preenchidos")]
    public int QtItensPreenchidos { get; set; }

    [Column("qt_chamadas_ia")]
    public int QtChamadasIa { get; set; }

    [Column("qt_tokens_entrada")]
    public int QtTokensEntrada { get; set; }

    [Column("qt_tokens_saida")]
    public int QtTokensSaida { get; set; }

    [Column("qt_segundos")]
    public decimal QtSegundos { get; set; }

    [Column("dt_cadastro")]
    public DateTime DtCadastro { get; set; } = DateTime.Now;
}
