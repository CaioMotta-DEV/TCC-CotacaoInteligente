/* =====================================================================
   TCC - Resposta inteligente de cotacoes
   Script 02 - Dados de exemplo para teste
   Execute depois do script 01_CriarTabelas.sql
   ---------------------------------------------------------------------
   As datas das cotacoes sao relativas a data atual (LOCALTIMESTAMP),
   assim as situacoes continuam coerentes em qualquer dia de execucao:
     Cotacao 1 - Em andamento (1 fornecedor ja respondeu)
     Cotacao 2 - Em analise   (prazo de encerramento ja venceu)
     Cotacao 3 - Em andamento (nenhum fornecedor respondeu)
   ===================================================================== */

-- Empresas (a empresa 1 e a empresa "logada" no portal - ver appsettings.json)
INSERT INTO tb_empresa (id_empresa, nm_razao_social, nm_fantasia, nr_cnpj, ds_email, nr_telefone, nm_cidade, sg_uf) VALUES
    (1, 'Metalúrgica Horizonte Ltda',   'Metalúrgica Horizonte', '12.345.678/0001-90', 'compras@horizonte.com.br',   '(31) 3333-1000', 'Belo Horizonte', 'MG'),
    (2, 'Alimentos Vale Verde S.A.',    'Vale Verde Alimentos',  '23.456.789/0001-01', 'suprimentos@valeverde.com.br','(34) 3222-2000', 'Uberlândia',     'MG'),
    (3, 'Construtora Pedra Forte Ltda', 'Pedra Forte',           '34.567.890/0001-12', 'compras@pedraforte.com.br',  '(32) 3211-3000', 'Juiz de Fora',   'MG');

-- Fornecedores
INSERT INTO tb_fornecedor (id_fornecedor, nm_razao_social, nm_fantasia, nr_cnpj, ds_email, nr_telefone, nm_contato, nm_cidade, sg_uf) VALUES
    (1, 'Alfa Distribuidora de Suprimentos Ltda', 'Alfa Suprimentos',   '45.678.901/0001-23', 'vendas@alfasuprimentos.com.br', '(31) 3444-4000', 'Mariana Souza',  'Contagem',   'MG'),
    (2, 'Beta Ferramentas e Máquinas Ltda',       'Beta Ferramentas',   '56.789.012/0001-34', 'comercial@betaferramentas.com', '(11) 3555-5000', 'Ricardo Lima',   'São Paulo',  'SP'),
    (3, 'Gama Papelaria e Informática Ltda',      'Gama Papelaria',     '67.890.123/0001-45', 'orcamentos@gamapapelaria.com',  '(21) 3666-6000', 'Juliana Castro', 'Rio de Janeiro', 'RJ');

-- Unidades de medida
INSERT INTO tb_unidade_medida (id_unidade_medida, sg_unidade, ds_unidade) VALUES
    (1, 'UN', 'Unidade'),
    (2, 'KG', 'Quilograma'),
    (3, 'CX', 'Caixa');

-- Produtos
INSERT INTO tb_produto (id_produto, nr_codigo_interno, ds_produto, id_unidade_medida, nr_ncm) VALUES
    (1, '100245', 'LUVA NITRÍLICA DESCARTÁVEL TAM. G - CAIXA C/ 100', 3, '4015.19.00'),
    (2, '200118', 'PARAFUSO SEXTAVADO M8 X 30 ZINCADO',               2, '7318.15.00'),
    (3, '300077', 'PAPEL SULFITE A4 75G - RESMA C/ 500 FOLHAS',       1, '4802.56.10');

-- Condicoes de pagamento
INSERT INTO tb_condicao_pagamento (id_condicao_pagamento, ds_condicao, qt_dias) VALUES
    (1, 'À vista',          0),
    (2, '28 dias',         28),
    (3, '30/60/90 dias',   30);

-- Cotacoes (todas da empresa 1)
INSERT INTO tb_cotacao (id_cotacao, id_empresa, nr_cotacao, nr_ano, ds_cotacao, nm_comprador, ds_observacao, dt_abertura, dt_encerramento, cd_situacao) VALUES
    (1, 1, 1, EXTRACT(YEAR FROM LOCALTIMESTAMP)::int, 'EPI e fixação - Manutenção industrial', 'Fernanda Oliveira', 'Entrega no almoxarifado central.',
        date_trunc('hour', LOCALTIMESTAMP) - interval '5 days',  date_trunc('hour', LOCALTIMESTAMP) + interval '10 days', 1),
    (2, 1, 2, EXTRACT(YEAR FROM LOCALTIMESTAMP)::int, 'Material de escritório - Administrativo', 'Carlos Menezes', NULL,
        date_trunc('hour', LOCALTIMESTAMP) - interval '20 days', date_trunc('hour', LOCALTIMESTAMP) - interval '2 days',  2),
    (3, 1, 3, EXTRACT(YEAR FROM LOCALTIMESTAMP)::int, 'Reposição de estoque - Almoxarifado', 'Fernanda Oliveira', 'Cotação com prazo curto.',
        date_trunc('hour', LOCALTIMESTAMP) - interval '1 day',   date_trunc('hour', LOCALTIMESTAMP) + interval '7 days',  1);

-- Itens das cotacoes
INSERT INTO tb_cotacao_item (id_cotacao_item, id_cotacao, nr_sequencia, id_produto, id_unidade_medida, qt_solicitada, vl_previsto, ds_aplicacao) VALUES
    (1, 1, 1, 1, 3,  20.000,  45.9000, 'Consumo'),
    (2, 1, 2, 2, 2,  15.500,  32.5000, 'Manutenção'),
    (3, 1, 3, 3, 1,  40.000,  27.9000, 'Consumo'),
    (4, 2, 1, 3, 1, 100.000,  26.5000, 'Consumo'),
    (5, 3, 1, 1, 3,  10.000,  46.0000, 'Consumo'),
    (6, 3, 2, 2, 2,   8.000,  33.0000, 'Industrialização');

-- Fornecedores participantes
INSERT INTO tb_cotacao_fornecedor (id_cotacao_fornecedor, id_cotacao, id_fornecedor, cd_situacao_participacao, dt_envio, dt_resposta) VALUES
    (1, 1, 1, 2, LOCALTIMESTAMP - interval '5 days',  LOCALTIMESTAMP - interval '1 day'),
    (2, 1, 2, 1, LOCALTIMESTAMP - interval '5 days',  NULL),
    (3, 1, 3, 1, LOCALTIMESTAMP - interval '5 days',  NULL),
    (4, 2, 3, 1, LOCALTIMESTAMP - interval '20 days', NULL),
    (5, 3, 1, 1, LOCALTIMESTAMP - interval '1 day',   NULL),
    (6, 3, 2, 1, LOCALTIMESTAMP - interval '1 day',   NULL);

-- Respostas (fornecedor 1 respondeu todos os itens da cotacao 1)
INSERT INTO tb_cotacao_resposta (id_cotacao_resposta, id_cotacao_fornecedor, id_cotacao_item, vl_unitario, ds_marca, ds_modelo, qt_prazo_entrega, id_condicao_pagamento, vl_frete, pc_icms, pc_ipi, ds_observacao, fl_declinado, dt_resposta) VALUES
    (1, 1, 1, 44.5000, 'Supermax', 'Nitrílica G', 5, 2, 0.00, 18.00, 0.00, NULL,                      FALSE, LOCALTIMESTAMP - interval '1 day'),
    (2, 1, 2, 31.9000, 'Ciser',    'M8x30',       7, 2, 0.00, 18.00, 5.00, 'Pronta entrega 10 kg.',   FALSE, LOCALTIMESTAMP - interval '1 day'),
    (3, 1, 3, 28.4000, 'Chamex',   'A4 75g',      3, 2, 0.00, 18.00, 0.00, NULL,                      FALSE, LOCALTIMESTAMP - interval '1 day');

-- Ajusta as sequences de identidade depois dos inserts com ID explicito
SELECT setval(pg_get_serial_sequence('tb_empresa',            'id_empresa'),            (SELECT MAX(id_empresa)            FROM tb_empresa));
SELECT setval(pg_get_serial_sequence('tb_fornecedor',         'id_fornecedor'),         (SELECT MAX(id_fornecedor)         FROM tb_fornecedor));
SELECT setval(pg_get_serial_sequence('tb_unidade_medida',     'id_unidade_medida'),     (SELECT MAX(id_unidade_medida)     FROM tb_unidade_medida));
SELECT setval(pg_get_serial_sequence('tb_produto',            'id_produto'),            (SELECT MAX(id_produto)            FROM tb_produto));
SELECT setval(pg_get_serial_sequence('tb_condicao_pagamento', 'id_condicao_pagamento'), (SELECT MAX(id_condicao_pagamento) FROM tb_condicao_pagamento));
SELECT setval(pg_get_serial_sequence('tb_cotacao',            'id_cotacao'),            (SELECT MAX(id_cotacao)            FROM tb_cotacao));
SELECT setval(pg_get_serial_sequence('tb_cotacao_item',       'id_cotacao_item'),       (SELECT MAX(id_cotacao_item)       FROM tb_cotacao_item));
SELECT setval(pg_get_serial_sequence('tb_cotacao_fornecedor', 'id_cotacao_fornecedor'), (SELECT MAX(id_cotacao_fornecedor) FROM tb_cotacao_fornecedor));
SELECT setval(pg_get_serial_sequence('tb_cotacao_resposta',   'id_cotacao_resposta'),   (SELECT MAX(id_cotacao_resposta)   FROM tb_cotacao_resposta));
