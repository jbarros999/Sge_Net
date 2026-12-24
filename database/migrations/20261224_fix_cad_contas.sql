-- Migration: Correções de integridade, tipos e índices do Plano de Contas (cad_contas)
-- Data: 2026-12-24
-- Idempotente: pode ser executada em sisger_e e sge_select após revisão das notas abaixo.

-- 1) Corrige conta 5202 (Encargos Sociais): possui filha 5202001 (Vale Transporte),
--    portanto deve ser Sintética (idNatureza = 1), não Analítica (2).
UPDATE cad_contas
   SET idNatureza = 1
 WHERE Codigo = '5202'
   AND idNatureza = 2;

-- 2) Cria o nível intermediário sintético 4101 ausente (pai de 4101001 e 4101002).
INSERT INTO cad_contas (idGUID, idNatureza, idStatus, idCategoria, Codigo, Descricao, DataCriacao, SaldoInicial)
SELECT UUID(), 1, 1, 8, '4101', 'Vendas de Mercadorias', UNIX_TIMESTAMP(), 0.000
  FROM DUAL
 WHERE NOT EXISTS (SELECT 1 FROM cad_contas WHERE Codigo = '4101');

-- 3) Schema de cad_contas:
--    - SaldoInicial: double(9,3) -> DECIMAL(16,2) (evita arredondamento float e teto de 999.999,999)
--    - idGUID/Codigo/Descricao: utf8mb3 -> utf8mb4
--    - Índice UNIQUE em Codigo
ALTER TABLE cad_contas
    MODIFY COLUMN idGUID       CHAR(36)    CHARACTER SET utf8mb4 COLLATE utf8mb4_swedish_ci NULL,
    MODIFY COLUMN Codigo       VARCHAR(8)  CHARACTER SET utf8mb4 COLLATE utf8mb4_swedish_ci NOT NULL DEFAULT '' COMMENT 'Codigo da conta',
    MODIFY COLUMN Descricao    VARCHAR(60) CHARACTER SET utf8mb4 COLLATE utf8mb4_swedish_ci NOT NULL DEFAULT '' COMMENT 'Nome da Conta',
    MODIFY COLUMN SaldoInicial DECIMAL(16,2) NOT NULL DEFAULT 0.00;

SET @uq_exists := (
    SELECT COUNT(*)
      FROM information_schema.STATISTICS
     WHERE TABLE_SCHEMA = DATABASE()
       AND TABLE_NAME = 'cad_contas'
       AND INDEX_NAME = 'UQ_cad_contas_Codigo'
);
SET @sql_uq := IF(@uq_exists = 0,
    'ALTER TABLE cad_contas ADD UNIQUE INDEX UQ_cad_contas_Codigo (Codigo)',
    'SELECT ''UQ_cad_contas_Codigo already exists'' AS info');
PREPARE stmt_uq FROM @sql_uq;
EXECUTE stmt_uq;
DEALLOCATE PREPARE stmt_uq;

-- 4) Alinha tipos de idConta / idContaDeb / idContaCred ao tipo de cad_contas.idConta (SMALLINT UNSIGNED),
--    eliminando limite de tinyint (127 com sinal / 255 sem sinal).
ALTER TABLE arq_lancto
    MODIFY COLUMN idContaDeb  SMALLINT UNSIGNED NOT NULL DEFAULT 0,
    MODIFY COLUMN idContaCred SMALLINT UNSIGNED NOT NULL DEFAULT 0;

ALTER TABLE arq_cpagaritensparc
    MODIFY COLUMN idContaDeb  SMALLINT UNSIGNED NULL DEFAULT 0,
    MODIFY COLUMN idContaCred SMALLINT UNSIGNED NULL DEFAULT 0;

ALTER TABLE arq_creceberitensparc
    MODIFY COLUMN idContaDeb  SMALLINT UNSIGNED NULL DEFAULT 0,
    MODIFY COLUMN idContaCred SMALLINT UNSIGNED NULL DEFAULT 0;

ALTER TABLE cad_transcontabil
    MODIFY COLUMN idContaDeb  SMALLINT UNSIGNED NOT NULL DEFAULT 0,
    MODIFY COLUMN idContaCred SMALLINT UNSIGNED NOT NULL DEFAULT 0;

ALTER TABLE arq_livrofiscal
    MODIFY COLUMN idConta     SMALLINT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Substitui o campo CODCON';

ALTER TABLE tab_lanctocontabilitens
    MODIFY COLUMN idContaDeb  SMALLINT UNSIGNED NOT NULL DEFAULT 0,
    MODIFY COLUMN idContaCred SMALLINT UNSIGNED NOT NULL DEFAULT 0;

-- ============================================================================
-- ITENS QUE EXIGEM REVISÃO CONTÁBIL MANUAL (NÃO ALTERADOS AUTOMATICAMENTE):
--
-- a) SaldoInicial = 500.00 na conta sintética idConta = 23 (5 - Despesas e Custos):
--    Transfira para uma conta analítica apropriada e zere a sintética:
--      UPDATE cad_contas SET SaldoInicial = 0.00 WHERE idConta = 23;
--
-- b) Descrição duplicada em idConta = 35 (2101 - Fornecedores, sintética) e
--    idConta = 17 (2101002 - Fornecedores, analítica):
--      UPDATE cad_contas SET Descricao = 'Fornecedores Diversos' WHERE idConta = 17;
--
-- c) Lançamentos/regras legadas em contas sintéticas (idConta = 21 e 23) e
--    lançamento com débito == crédito (idLancto = 9, conta 13 -> 13):
--      - arq_lancto: idLancto 8 (deb 23), idLancto 18..25 e 29 (cred 21), idLancto 9 (13 -> 13)
--      - arq_cpagaritensparc: registros com idContaDeb = 23 ou 13 -> 13
--      - arq_livrofiscal: 2 registros com idConta = 23
--      - cad_transcontabil: revisar mapeamentos idContaDeb / idContaCred (ex.: id 9 aponta para 21 sintética)
-- ============================================================================
