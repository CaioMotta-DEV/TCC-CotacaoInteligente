# Portal de compras — Resposta inteligente de cotações

Protótipo de um portal de compras para o TCC *Resposta inteligente de cotações por importação do orçamento do fornecedor*.

A empresa compradora cria cotações e as envia aos fornecedores. Pelo botão **Representar**, a mesma pessoa entra no portal como o fornecedor e responde a cotação. O botão **Preenchimento inteligente** já aparece na tela do fornecedor, mas ainda não interpreta orçamentos: essa etapa vem a seguir.

Não há login. A empresa “logada” é a definida em `Portal:IdEmpresaLogada` (por padrão, a empresa `1` dos dados de exemplo).

---

## O que o sistema faz

1. A empresa vê a lista de cotações, filtra por texto, situação e período de abertura, e abre, edita ou exclui uma cotação.
2. Ao criar uma cotação, informa descrição, comprador, prazos, itens (produto, unidade, quantidade) e os fornecedores participantes. **Salvar e enviar** grava a cotação como **Em andamento**.
3. Na visualização, a aba *Fornecedores* tem o botão **Representar**. O cabeçalho passa a mostrar o fornecedor e a navegação vai para a tela de resposta.
4. O fornecedor responde item a item ou em lote (**Responder todas**), declina um item ou registra **Não participar**.
5. Quando todos os fornecedores retornam, ou quando o prazo de encerramento acaba, a cotação vai para **Em análise** e o fornecedor só visualiza.

| Situação | Quando acontece |
|---|---|
| Cotação **Em andamento** | Ao ser criada e enviada |
| Cotação **Em análise** | Todos os fornecedores retornaram (responderam todos os itens ou não participaram), ou o prazo de encerramento acabou |
| Fornecedor **Respondida** | Todos os itens com resposta (ofertados ou declinados) |
| Fornecedor **Não participou** | Clicou em **Não participar** |

Essas regras estão no SQL de `Dados/Consultas/Situacao.xml` e são aplicadas pelo `SituacaoServico` sempre que itens, fornecedores ou respostas mudam. Cotações com prazo vencido também são atualizadas ao carregar a lista.

---

## Arquitetura

Aplicação **Blazor Web App** com renderização interativa no servidor. O clique de um botão chama o método C# no servidor pelo circuito SignalR; não há API REST separada nem JavaScript intermediário para as regras de negócio.

```
Navegador
    |
    |  SignalR (circuito Blazor Server)
    v
Páginas Razor (Components/Pages)
    |
    v
Serviços (Servicos/)          Sessão (SessaoPortal, um objeto por aba)
    |
    +-- Leituras e alguns comandos de situação
    |       GerenciadorConsultas  ->  SQL em Dados/Consultas/*.xml
    |       Entity Framework      ->  SqlQueryRaw / ExecuteSqlRaw
    |
    +-- Inclusão, alteração e exclusão
            Entidades (Dados/Entidades)  ->  DbContext (ContextoPortal)
                    |
                    v
              PostgreSQL (database TCC)
```

| Camada | Onde está | Papel |
|---|---|---|
| Interface | `Components/` | Páginas, layout, janelas e componentes compartilhados. DevExpress Blazor (tema Fluent). |
| Sessão | `Servicos/SessaoPortal.cs` | Empresa logada e, quando houver, o fornecedor representado. Vive só na aba do navegador. |
| Regras | `Servicos/` | Cotação, resposta, situação e cadastros de apoio (produtos, unidades, fornecedores). |
| Leitura | `Dados/Consultas/*.xml` | SQL das telas. Cada arquivo é um módulo; cada tag `<consulta nome="...">` é uma query. |
| Gravação | `Dados/Entidades/` + `ContextoPortal` | Mapeamento Entity Framework das tabelas. |
| Banco | `Banco/*.sql` | Criação das tabelas e dados de exemplo. |

O `Program.cs` registra o DevExpress, a cultura `pt-BR`, uma fábrica de `DbContext` (um contexto por operação, para não compartilhar o mesmo contexto dentro do circuito do Blazor) e os serviços da aplicação. O `GerenciadorConsultas` lê os XML uma vez, na subida, a partir da pasta copiada para a saída do build.

### Leituras e gravações

As telas não montam SQL no C#. O serviço pede a consulta pelo nome:

```csharp
ConsultarAsync<CotacaoResumo>("ListarCotacoes", parametros);
```

O `GerenciadorConsultas` devolve o texto do XML (chave `Modulo.NomeDaConsulta`, por exemplo `Cotacao.ListarCotacoes`). O Entity Framework executa com `Database.SqlQueryRaw<T>`. O alias entre aspas no SQL precisa ter o mesmo nome da propriedade da classe em `Modelos/`:

```sql
SELECT c.id_cotacao AS "IdCotacao", c.ds_cotacao AS "DsCotacao"
```

Parâmetros usam `@nome` e são criados com tipo Npgsql (`Parametro("id_empresa", valor, NpgsqlDbType.Integer)`). Isso permite filtros opcionais no estilo `@parametro IS NULL OR ...`.

Incluir, alterar e excluir cotação, itens, participantes e respostas passa pelas entidades do Entity Framework. Excluir a cotação remove itens, fornecedores e respostas por `ON DELETE CASCADE`.

Para acrescentar uma consulta: crie a tag `<consulta>` no XML do módulo e chame `ConsultarAsync<SuaClasse>("NomeDaConsulta", ...)` no serviço. Como o XML é copiado no build, reinicie o portal para a consulta nova valer.

### Banco de dados

Scripts em `Banco/`. O `01_CriarTabelas.sql` apaga e recria o schema; o `02_PopularTabelas.sql` insere três empresas, fornecedores, produtos e cotações de exemplo. Os dois podem ser executados de novo para voltar ao estado inicial.

| Tabela | Conteúdo |
|---|---|
| `tb_empresa` | Empresas compradoras. A de `id_empresa = 1` é a logada por padrão. |
| `tb_fornecedor` | Fornecedores |
| `tb_unidade_medida` | Unidades (UN, KG, CX) |
| `tb_produto` | Catálogo (código interno, descrição, NCM) |
| `tb_condicao_pagamento` | Condições ofertadas na resposta |
| `tb_cotacao` | Cabeçalho (número, prazos, situação) |
| `tb_cotacao_item` | Itens solicitados |
| `tb_cotacao_fornecedor` | Participantes e a situação de cada um |
| `tb_cotacao_resposta` | Resposta por item (preço, marca, prazo, impostos) |

Colunas em minúsculas, no formato `<prefixo>_<nome>`, para não precisar de aspas no PostgreSQL:

| Prefixo | Significado | Exemplo |
|---|---|---|
| `id_` | Identificador (PK/FK) | `id_cotacao` |
| `cd_` | Código de domínio (enum) | `cd_situacao` |
| `nr_` | Número ou documento | `nr_cotacao`, `nr_cnpj` |
| `nm_` | Nome | `nm_razao_social` |
| `ds_` | Descrição ou texto livre | `ds_cotacao` |
| `sg_` | Sigla | `sg_uf` |
| `dt_` | Data e hora | `dt_encerramento` |
| `vl_` | Valor monetário | `vl_unitario` |
| `qt_` | Quantidade | `qt_solicitada` |
| `pc_` | Percentual | `pc_icms` |
| `fl_` | Flag | `fl_ativo` |

Constraints usam os prefixos `pk_`, `fk_`, `uq_`, `ck_` e `ix_`. Tabelas usam `tb_`.

### Tecnologias

| Camada | Tecnologia |
|---|---|
| Linguagem | C# / .NET 10 |
| Interface | Blazor Web App (interativo no servidor) e DevExpress Blazor 26.1 |
| Acesso a dados | Entity Framework Core 10 e Npgsql |
| Banco | PostgreSQL |

---

## Estrutura do projeto

```
TCC-CotacaoInteligente/
├── Banco/
│   ├── 01_CriarTabelas.sql
│   └── 02_PopularTabelas.sql
├── PortalCompras.slnx
└── src/PortalCompras/
    ├── Program.cs
    ├── appsettings.json                      Configuração pública (sem senha)
    ├── appsettings.Development.example.json  Modelo da connection string local
    ├── Components/
    │   ├── Pages/Cotacoes/                   Lista e janela da empresa
    │   ├── Pages/Fornecedores/               Resposta do fornecedor
    │   ├── Layout/                           Cabeçalho, toasts e diálogos
    │   └── Shared/
    ├── Dados/
    │   ├── ContextoPortal.cs
    │   ├── Entidades/
    │   └── Consultas/                        XML + GerenciadorConsultas
    ├── Modelos/
    ├── Servicos/
    ├── Enums/
    ├── Resources/                            Mensagens, enumeradores e textos do DevExpress
    └── wwwroot/css/
```

---

## Como executar localmente

### Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL com permissão para criar um database

O DevExpress usado aqui é de avaliação. Sem a chave de licença o projeto compila e abre, com os avisos `DX1000`/`DX1001` no build e uma faixa de avaliação no topo da página. Para registrar uma licença de avaliação ou uma assinatura, baixe o `DevExpress_License.txt` no [Client Center](https://www.devexpress.com/ClientCenter/DownloadManager/) e salve em:

- macOS: `~/Library/Application Support/DevExpress/DevExpress_License.txt`
- Windows: `%AppData%\DevExpress\`
- Linux: `~/.config/DevExpress/`

Não commite esse arquivo.

### 1. Banco

Crie o database `TCC` e aplique os scripts (a ordem importa). Exemplo com `psql`:

```bash
createdb -h localhost -U postgres TCC
psql -h localhost -U postgres -d TCC -f Banco/01_CriarTabelas.sql
psql -h localhost -U postgres -d TCC -f Banco/02_PopularTabelas.sql
```

Rodar os dois scripts de novo recria as tabelas e os dados de exemplo.

### 2. Connection string

A senha do banco não fica no repositório. Copie o modelo e preencha a senha só na sua máquina:

```bash
cp src/PortalCompras/appsettings.Development.example.json src/PortalCompras/appsettings.Development.json
```

O arquivo copiado está no `.gitignore`. O `appsettings.json` versionado deixa a connection string vazia; em Development o ASP.NET Core usa o arquivo local por cima dele.

`Portal:IdEmpresaLogada` no `appsettings.json` define qual empresa aparece como logada. O valor `1` corresponde à Metalúrgica Horizonte dos dados de exemplo.

### 3. Subir o portal

Na raiz do repositório:

```bash
dotnet run --project src/PortalCompras/PortalCompras.csproj --launch-profile http
```

Abra **http://localhost:5027**. Para encerrar, use `Ctrl+C`.

Também dá para abrir `PortalCompras.slnx` no Visual Studio, no Rider ou no VS Code com C# Dev Kit e usar o perfil **http**.
