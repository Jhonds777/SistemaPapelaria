-- =====================================================================
--  SISTEMA GERENCIADOR DE PAPELARIA
--  Script completo: criação do banco, tabelas, views e massa de teste
--  SGBD: MySQL 8.0.16 ou superior (necessário para as CHECK constraints)
--  Como executar:  mysql -u root -p < papelaria.sql
--  (ou abrir no MySQL Workbench e executar o script inteiro)
-- =====================================================================

SET NAMES utf8mb4;

-- ATENÇÃO: Este script executa DROP DATABASE IF EXISTS papelaria e recria
-- o banco do zero com dados de demonstração. Não execute em banco com dados reais.

DROP DATABASE IF EXISTS papelaria;
CREATE DATABASE papelaria CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE papelaria;

-- ---------------------------------------------------------------------
-- 1. PERFIS (controle de permissões por usuário)
-- ---------------------------------------------------------------------
CREATE TABLE perfis (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(30) NOT NULL UNIQUE,
    descricao VARCHAR(150) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 2. USUÁRIOS
-- ---------------------------------------------------------------------
CREATE TABLE usuarios (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(100) NOT NULL,
    login VARCHAR(30) NOT NULL UNIQUE,
    senha_hash CHAR(64) NOT NULL,
    senha_salt CHAR(32) NOT NULL,
    perfil_id INT NOT NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_usuarios_perfil FOREIGN KEY (perfil_id) REFERENCES perfis (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 3. CLIENTES
-- ---------------------------------------------------------------------
CREATE TABLE clientes (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(100) NOT NULL,
    cpf CHAR(11) NULL UNIQUE,
    email VARCHAR(100) NULL,
    telefone VARCHAR(20) NULL,
    endereco VARCHAR(150) NULL,
    cidade VARCHAR(60) NULL,
    uf CHAR(2) NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_clientes_nome (nome)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 4. CATEGORIAS
-- ---------------------------------------------------------------------
CREATE TABLE categorias (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(60) NOT NULL UNIQUE,
    descricao VARCHAR(150) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 5. FORNECEDORES
-- ---------------------------------------------------------------------
CREATE TABLE fornecedores (
    id INT AUTO_INCREMENT PRIMARY KEY,
    razao_social VARCHAR(120) NOT NULL,
    cnpj CHAR(14) NOT NULL UNIQUE,
    email VARCHAR(100) NULL,
    telefone VARCHAR(20) NULL,
    contato VARCHAR(80) NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 6. PRODUTOS
-- ---------------------------------------------------------------------
CREATE TABLE produtos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(20) NOT NULL UNIQUE,
    nome VARCHAR(120) NOT NULL,
    descricao VARCHAR(255) NULL,
    categoria_id INT NOT NULL,
    preco_custo DECIMAL(10,2) NOT NULL DEFAULT 0,
    preco_venda DECIMAL(10,2) NOT NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_produtos_nome (nome),
    CONSTRAINT fk_produtos_categoria FOREIGN KEY (categoria_id) REFERENCES categorias (id),
    CONSTRAINT chk_produtos_precos CHECK (preco_custo >= 0 AND preco_venda >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 7. ESTOQUE (1:1 com produtos - separa o dado volátil do cadastro)
-- ---------------------------------------------------------------------
CREATE TABLE estoque (
    produto_id INT NOT NULL PRIMARY KEY,
    quantidade INT NOT NULL DEFAULT 0,
    estoque_minimo INT NOT NULL DEFAULT 5,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_estoque_produto FOREIGN KEY (produto_id) REFERENCES produtos (id) ON DELETE CASCADE,
    CONSTRAINT chk_estoque_quantidade CHECK (quantidade >= 0 AND estoque_minimo >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 8. PRODUTO_FORNECEDOR  (N:N  Fornecedor <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE produto_fornecedor (
    produto_id INT NOT NULL,
    fornecedor_id INT NOT NULL,
    preco_compra DECIMAL(10,2) NOT NULL,
    PRIMARY KEY (produto_id, fornecedor_id),
    CONSTRAINT fk_pf_produto FOREIGN KEY (produto_id) REFERENCES produtos (id) ON DELETE CASCADE,
    CONSTRAINT fk_pf_fornecedor FOREIGN KEY (fornecedor_id) REFERENCES fornecedores (id) ON DELETE CASCADE,
    CONSTRAINT chk_pf_preco CHECK (preco_compra >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 9. FORMAS DE PAGAMENTO
-- ---------------------------------------------------------------------
CREATE TABLE formas_pagamento (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(40) NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 10. VENDAS
-- ---------------------------------------------------------------------
CREATE TABLE vendas (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cliente_id INT NULL,
    usuario_id INT NOT NULL,
    forma_pagamento_id INT NOT NULL,
    data_venda DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    subtotal DECIMAL(12,2) NOT NULL,
    desconto DECIMAL(12,2) NOT NULL DEFAULT 0,
    valor_total DECIMAL(12,2) NOT NULL,
    status ENUM('CONCLUIDA','CANCELADA') NOT NULL DEFAULT 'CONCLUIDA',
    INDEX idx_vendas_data (data_venda),
    CONSTRAINT fk_vendas_cliente FOREIGN KEY (cliente_id) REFERENCES clientes (id),
    CONSTRAINT fk_vendas_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id),
    CONSTRAINT fk_vendas_forma FOREIGN KEY (forma_pagamento_id) REFERENCES formas_pagamento (id),
    CONSTRAINT chk_vendas_valores CHECK (subtotal >= 0 AND desconto >= 0 AND valor_total >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 11. ITENS_VENDA  (N:N  Venda <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_venda (
    venda_id INT NOT NULL,
    produto_id INT NOT NULL,
    quantidade INT NOT NULL,
    preco_unitario DECIMAL(10,2) NOT NULL,
    desconto_percentual DECIMAL(5,2) NOT NULL DEFAULT 0,
    subtotal DECIMAL(12,2) NOT NULL,
    PRIMARY KEY (venda_id, produto_id),
    CONSTRAINT fk_iv_venda FOREIGN KEY (venda_id) REFERENCES vendas (id) ON DELETE CASCADE,
    CONSTRAINT fk_iv_produto FOREIGN KEY (produto_id) REFERENCES produtos (id),
    CONSTRAINT chk_iv_valores CHECK (quantidade > 0 AND preco_unitario >= 0 AND desconto_percentual BETWEEN 0 AND 100)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 12. PEDIDOS DE COMPRA
-- ---------------------------------------------------------------------
CREATE TABLE pedidos_compra (
    id INT AUTO_INCREMENT PRIMARY KEY,
    fornecedor_id INT NOT NULL,
    usuario_id INT NOT NULL,
    data_pedido DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_recebimento DATETIME NULL,
    status ENUM('ABERTO','RECEBIDO','CANCELADO') NOT NULL DEFAULT 'ABERTO',
    valor_total DECIMAL(12,2) NOT NULL DEFAULT 0,
    CONSTRAINT fk_pc_fornecedor FOREIGN KEY (fornecedor_id) REFERENCES fornecedores (id),
    CONSTRAINT fk_pc_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id),
    CONSTRAINT chk_pc_valor CHECK (valor_total >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 13. ITENS_PEDIDO_COMPRA  (N:N  Pedido de compra <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_pedido_compra (
    pedido_id INT NOT NULL,
    produto_id INT NOT NULL,
    quantidade INT NOT NULL,
    preco_unitario DECIMAL(10,2) NOT NULL,
    PRIMARY KEY (pedido_id, produto_id),
    CONSTRAINT fk_ipc_pedido FOREIGN KEY (pedido_id) REFERENCES pedidos_compra (id) ON DELETE CASCADE,
    CONSTRAINT fk_ipc_produto FOREIGN KEY (produto_id) REFERENCES produtos (id),
    CONSTRAINT chk_ipc_valores CHECK (quantidade > 0 AND preco_unitario >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 14. PROMOÇÕES
-- ---------------------------------------------------------------------
CREATE TABLE promocoes (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(80) NOT NULL,
    percentual_desconto DECIMAL(5,2) NOT NULL,
    data_inicio DATE NOT NULL,
    data_fim DATE NOT NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    CONSTRAINT chk_promocoes_valores CHECK (percentual_desconto > 0 AND percentual_desconto <= 100 AND data_fim >= data_inicio)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 15. PROMOCAO_PRODUTO  (N:N  Promoção <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE promocao_produto (
    promocao_id INT NOT NULL,
    produto_id INT NOT NULL,
    PRIMARY KEY (promocao_id, produto_id),
    CONSTRAINT fk_pp_promocao FOREIGN KEY (promocao_id) REFERENCES promocoes (id) ON DELETE CASCADE,
    CONSTRAINT fk_pp_produto FOREIGN KEY (produto_id) REFERENCES produtos (id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 16. MOVIMENTAÇÕES DE ESTOQUE (entradas e saídas)
-- ---------------------------------------------------------------------
CREATE TABLE movimentacoes_estoque (
    id INT AUTO_INCREMENT PRIMARY KEY,
    produto_id INT NOT NULL,
    tipo ENUM('ENTRADA','SAIDA') NOT NULL,
    quantidade INT NOT NULL,
    motivo VARCHAR(100) NULL,
    usuario_id INT NOT NULL,
    venda_id INT NULL,
    pedido_compra_id INT NULL,
    data_hora DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_mov_produto_data (produto_id, data_hora),
    CONSTRAINT fk_mov_produto FOREIGN KEY (produto_id) REFERENCES produtos (id),
    CONSTRAINT fk_mov_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id),
    CONSTRAINT fk_mov_venda FOREIGN KEY (venda_id) REFERENCES vendas (id) ON DELETE SET NULL,
    CONSTRAINT fk_mov_pedido FOREIGN KEY (pedido_compra_id) REFERENCES pedidos_compra (id) ON DELETE SET NULL,
    CONSTRAINT chk_mov_quantidade CHECK (quantidade > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- 17. AUDITORIA DE OPERAÇÕES
-- ---------------------------------------------------------------------
CREATE TABLE auditoria (
    id INT AUTO_INCREMENT PRIMARY KEY,
    usuario_id INT NULL,
    acao VARCHAR(30) NOT NULL,
    tabela VARCHAR(40) NOT NULL,
    registro_id INT NULL,
    detalhes VARCHAR(255) NULL,
    data_hora DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_auditoria_data (data_hora),
    CONSTRAINT fk_auditoria_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ---------------------------------------------------------------------
-- VIEWS
-- ---------------------------------------------------------------------

-- Produtos com categoria, estoque e promoção vigente (maior desconto ativo hoje)
CREATE VIEW vw_produtos_estoque AS
SELECT p.id, p.codigo, p.nome, p.descricao, p.categoria_id, c.nome AS categoria,
       p.preco_custo, p.preco_venda, p.ativo,
       e.quantidade, e.estoque_minimo,
       COALESCE((SELECT MAX(pr.percentual_desconto)
                   FROM promocao_produto pp
                   JOIN promocoes pr ON pr.id = pp.promocao_id
                  WHERE pp.produto_id = p.id
                    AND pr.ativo = 1
                    AND CURDATE() BETWEEN pr.data_inicio AND pr.data_fim), 0) AS percentual_promocao
  FROM produtos p
  JOIN categorias c ON c.id = p.categoria_id
  JOIN estoque e ON e.produto_id = p.id;

-- Produtos ativos com estoque igual ou abaixo do mínimo
CREATE VIEW vw_estoque_baixo AS
SELECT * FROM vw_produtos_estoque
 WHERE ativo = 1 AND quantidade <= estoque_minimo;

-- Vendas com nomes (histórico de vendas)
CREATE VIEW vw_vendas_detalhadas AS
SELECT v.id, v.data_venda,
       v.cliente_id, COALESCE(c.nome, 'Consumidor final') AS cliente,
       v.usuario_id, u.nome AS vendedor,
       v.forma_pagamento_id, fp.nome AS forma_pagamento,
       v.subtotal, v.desconto, v.valor_total, v.status
  FROM vendas v
  LEFT JOIN clientes c ON c.id = v.cliente_id
  JOIN usuarios u ON u.id = v.usuario_id
  JOIN formas_pagamento fp ON fp.id = v.forma_pagamento_id;



-- =====================================================================
--  MASSA DE TESTE PARA DEMONSTRAÇÃO
--  Usuários:  admin / admin123   |   vendedor / vend123   |   estoquista / estq123
-- =====================================================================

INSERT INTO perfis (nome, descricao) VALUES
  ('Administrador', 'Acesso total ao sistema'),
  ('Vendedor', 'Vendas, clientes, consulta de produtos e histórico'),
  ('Estoquista', 'Produtos, categorias, fornecedores, estoque e compras');

INSERT INTO usuarios (nome, login, senha_hash, senha_salt, perfil_id) VALUES
  ('Administrador do Sistema', 'admin', 'c99c81a158b5895ad6423c9765aa5f996ec1955a6689252ba70d76b4ca88b29b', '21232f297a57a5a743894a0e4a801fc3', 1),
  ('Vera Vendedora', 'vendedor', '5068ac30f344b0e8684ae56fa487df42329c1dc933e14d11a7ae492e43a190c9', '0407e8c8285ab85509ac2884025dcf42', 2),
  ('Eduardo Estoquista', 'estoquista', 'eb6b8a6cd68deba646cf019bfb35b4168dc72b391d0ae1891ddba2a839f38050', '1e754b388ad580153b5b6eb54000aeb5', 3);

INSERT INTO categorias (nome, descricao) VALUES
  ('Cadernos e Blocos', 'Cadernos, blocos de notas e agendas'),
  ('Canetas e Lápis', 'Escrita em geral'),
  ('Material Escolar', 'Itens básicos para o dia a dia escolar'),
  ('Material de Escritório', 'Papéis, grampeadores, pastas e afins'),
  ('Informática', 'Periféricos e acessórios'),
  ('Impressoras e Cartuchos', 'Impressoras, cartuchos e papéis especiais'),
  ('Livros', 'Livros didáticos e de referência'),
  ('Arte e Desenho', 'Tintas, pincéis e lápis de cor');

INSERT INTO formas_pagamento (nome) VALUES
  ('Dinheiro'),
  ('Cartão de Crédito'),
  ('Cartão de Débito'),
  ('Pix');

INSERT INTO fornecedores (razao_social, cnpj, email, telefone, contato) VALUES
  ('Distribuidora Papel & Cia Ltda', '11222333000181', 'vendas@papelecia.com.br', '(11) 3333-1001', 'Marcos Pereira'),
  ('TechSuprimentos Informática S.A.', '22333444000181', 'comercial@techsuprimentos.com.br', '(11) 3333-2002', 'Juliana Nunes'),
  ('Editora Saber Livros Ltda', '33444555000181', 'pedidos@editorasaber.com.br', '(21) 3333-3003', 'Roberto Dias'),
  ('Atacado Escolar Brasil Ltda', '44555666000181', 'atendimento@atacadoescolar.com.br', '(31) 3333-4004', 'Patrícia Gomes');

INSERT INTO clientes (nome, cpf, email, telefone, endereco, cidade, uf) VALUES
  ('Ana Beatriz Souza', '52998224725', 'ana.souza@email.com', '(11) 91234-5601', 'Rua das Acácias, 120', 'São Paulo', 'SP'),
  ('Carlos Eduardo Lima', '11144477735', 'carlos.lima@email.com', '(11) 91234-5602', 'Av. Brasil, 850', 'São Paulo', 'SP'),
  ('Fernanda Oliveira', '39053344705', 'fernanda.o@email.com', '(19) 91234-5603', 'Rua XV de Novembro, 45', 'Campinas', 'SP'),
  ('João Pedro Santos', '12345678909', 'joao.santos@email.com', '(21) 91234-5604', 'Rua do Catete, 300', 'Rio de Janeiro', 'RJ'),
  ('Mariana Costa Alves', '98765432100', 'mariana.alves@email.com', '(31) 91234-5605', 'Av. Afonso Pena, 1500', 'Belo Horizonte', 'MG'),
  ('Rafael Almeida', '24681357928', 'rafael.almeida@email.com', '(41) 91234-5606', 'Rua das Flores, 77', 'Curitiba', 'PR'),
  ('Luciana Ferreira', '13579246828', 'luciana.f@email.com', '(51) 91234-5607', 'Rua da Praia, 18', 'Porto Alegre', 'RS'),
  ('Pedro Henrique Martins', NULL, 'pedro.martins@email.com', '(11) 91234-5608', 'Rua Augusta, 900', 'São Paulo', 'SP');

INSERT INTO produtos (codigo, nome, categoria_id, preco_custo, preco_venda) VALUES
  ('CAD001', 'Caderno Universitário 10 Matérias 160 fls', 1, 12.50, 24.90),
  ('CAD002', 'Caderno Brochura Capa Dura 96 fls', 1, 6.00, 12.90),
  ('CAD003', 'Bloco de Notas Adesivas 76x76mm', 1, 3.20, 7.50),
  ('CAD004', 'Agenda Executiva 2027', 1, 18.00, 39.90),
  ('CAN001', 'Caneta Esferográfica Azul', 2, 1.00, 2.50),
  ('CAN002', 'Caneta Gel Preta 0,7mm', 2, 3.00, 6.90),
  ('CAN003', 'Lápis Preto HB nº 2', 2, 0.60, 1.50),
  ('CAN004', 'Marca-Texto Amarelo', 2, 2.20, 4.90),
  ('CAN005', 'Lapiseira 0,5mm', 2, 5.00, 11.90),
  ('MAT001', 'Borracha Branca Macia', 3, 0.80, 2.20),
  ('MAT002', 'Apontador com Depósito', 3, 1.50, 3.90),
  ('MAT003', 'Régua 30cm Cristal', 3, 1.20, 3.50),
  ('MAT004', 'Cola Branca 90g', 3, 2.50, 5.90),
  ('MAT005', 'Tesoura Escolar sem Ponta', 3, 4.00, 9.90),
  ('MAT006', 'Mochila Escolar Juvenil', 3, 55.00, 119.90),
  ('ESC001', 'Grampeador 26/6 Médio', 4, 12.00, 24.90),
  ('ESC002', 'Caixa de Grampos 26/6 (5.000 un)', 4, 3.50, 8.50),
  ('ESC003', 'Papel Sulfite A4 75g (resma 500 fls)', 4, 19.00, 32.90),
  ('ESC004', 'Pasta Suspensa Marmorizada', 4, 1.80, 4.50),
  ('ESC005', 'Fita Adesiva Transparente 45mm', 4, 3.00, 7.90),
  ('INF001', 'Pen Drive 64GB USB 3.0', 5, 28.00, 54.90),
  ('INF002', 'Mouse Óptico USB', 5, 14.00, 29.90),
  ('INF003', 'Teclado USB ABNT2', 5, 32.00, 64.90),
  ('INF004', 'Mouse Pad Comum', 5, 5.00, 12.90),
  ('IMP001', 'Impressora Multifuncional Jato de Tinta', 6, 480.00, 799.00),
  ('IMP002', 'Cartucho Preto Compatível', 6, 35.00, 69.90),
  ('IMP003', 'Cartucho Colorido Compatível', 6, 42.00, 84.90),
  ('IMP004', 'Papel Fotográfico A4 (20 fls)', 6, 9.00, 19.90),
  ('LIV001', 'Dicionário Escolar da Língua Portuguesa', 7, 22.00, 44.90),
  ('LIV002', 'Atlas Geográfico Escolar', 7, 28.00, 54.90),
  ('ART001', 'Caixa de Lápis de Cor 24 cores', 8, 9.00, 19.90),
  ('ART002', 'Tinta Guache 6 cores', 8, 6.00, 13.90),
  ('ART003', 'Pincel Chato nº 10', 8, 2.00, 5.50);

INSERT INTO estoque (produto_id, quantidade, estoque_minimo) VALUES
  (1, 77, 15),
  (2, 59, 15),
  (3, 95, 20),
  (4, 25, 8),
  (5, 296, 50),
  (6, 115, 30),
  (7, 385, 80),
  (8, 87, 20),
  (9, 45, 10),
  (10, 198, 40),
  (11, 148, 30),
  (12, 120, 25),
  (13, 100, 20),
  (14, 59, 15),
  (15, 17, 5),
  (16, 35, 8),
  (17, 70, 15),
  (18, 147, 30),
  (19, 200, 40),
  (20, 78, 20),
  (21, 49, 8),
  (22, 44, 8),
  (23, 21, 6),
  (24, 4, 6),
  (25, 7, 3),
  (26, 3, 5),
  (27, 34, 5),
  (28, 40, 10),
  (29, 29, 6),
  (30, 11, 4),
  (31, 68, 15),
  (32, 49, 10),
  (33, 3, 6);

INSERT INTO produto_fornecedor (produto_id, fornecedor_id, preco_compra) VALUES
  (1, 4, 12.50),
  (2, 4, 6.00),
  (3, 1, 3.20),
  (4, 1, 18.00),
  (5, 4, 1.00),
  (6, 4, 3.00),
  (7, 4, 0.60),
  (8, 4, 2.20),
  (9, 4, 5.00),
  (10, 4, 0.80),
  (11, 4, 1.50),
  (12, 4, 1.20),
  (13, 4, 2.50),
  (14, 4, 4.00),
  (15, 4, 55.00),
  (16, 1, 12.00),
  (17, 1, 3.50),
  (18, 1, 19.00),
  (19, 1, 1.80),
  (20, 1, 3.00),
  (21, 2, 28.00),
  (22, 2, 14.00),
  (23, 2, 32.00),
  (24, 2, 5.00),
  (25, 2, 480.00),
  (26, 2, 35.00),
  (27, 2, 42.00),
  (28, 2, 9.00),
  (29, 3, 22.00),
  (30, 3, 28.00),
  (31, 4, 9.00),
  (32, 4, 6.00),
  (33, 4, 2.00);

INSERT INTO promocoes (nome, percentual_desconto, data_inicio, data_fim, ativo) VALUES
  ('Volta às Aulas', 10, DATE_SUB(CURDATE(), INTERVAL 15 DAY), DATE_ADD(CURDATE(), INTERVAL 30 DAY), 1),
  ('Liquidação de Informática', 15, DATE_SUB(CURDATE(), INTERVAL 15 DAY), DATE_ADD(CURDATE(), INTERVAL 15 DAY), 1),
  ('Natal 2025 (encerrada)', 20, '2025-12-01', '2025-12-31', 0);

INSERT INTO promocao_produto (promocao_id, produto_id) VALUES
  (1, 1),
  (1, 2),
  (1, 7),
  (1, 15),
  (1, 31),
  (2, 22),
  (2, 23),
  (2, 24),
  (3, 4);

INSERT INTO pedidos_compra (fornecedor_id, usuario_id, data_pedido, data_recebimento, status, valor_total) VALUES
  (2, 3, DATE_SUB(NOW(), INTERVAL 20 DAY), DATE_SUB(NOW(), INTERVAL 18 DAY), 'RECEBIDO', 840.00),
  (4, 3, DATE_SUB(NOW(), INTERVAL 1 DAY), NULL, 'ABERTO', 180.00);

INSERT INTO itens_pedido_compra (pedido_id, produto_id, quantidade, preco_unitario) VALUES
  (1, 21, 10, 28.00),
  (1, 22, 10, 14.00),
  (1, 27, 10, 42.00),
  (2, 33, 50, 2.00),
  (2, 10, 100, 0.80);

INSERT INTO vendas (cliente_id, usuario_id, forma_pagamento_id, data_venda, subtotal, desconto, valor_total, status) VALUES
  (1, 2, 1, DATE_SUB(NOW(), INTERVAL 9 DAY), 55.97, 0.00, 55.97, 'CONCLUIDA'),
  (NULL, 2, 3, DATE_SUB(NOW(), INTERVAL 8 DAY), 75.80, 0.00, 75.80, 'CONCLUIDA'),
  (3, 1, 2, DATE_SUB(NOW(), INTERVAL 7 DAY), 102.24, 0.00, 102.24, 'CONCLUIDA'),
  (2, 2, 2, DATE_SUB(NOW(), INTERVAL 5 DAY), 1023.70, 0.00, 1023.70, 'CONCLUIDA'),
  (NULL, 2, 4, DATE_SUB(NOW(), INTERVAL 4 DAY), 83.74, 0.00, 83.74, 'CONCLUIDA'),
  (5, 1, 4, DATE_SUB(NOW(), INTERVAL 3 DAY), 144.21, 0.00, 144.21, 'CONCLUIDA'),
  (4, 2, 1, DATE_SUB(NOW(), INTERVAL 2 DAY), 127.30, 5.00, 122.30, 'CONCLUIDA'),
  (NULL, 2, 3, DATE_SUB(NOW(), INTERVAL 1 DAY), 38.10, 0.00, 38.10, 'CONCLUIDA'),
  (6, 1, 4, DATE_SUB(NOW(), INTERVAL 3 HOUR), 103.87, 0.00, 103.87, 'CONCLUIDA'),
  (7, 2, 2, DATE_SUB(NOW(), INTERVAL 1 DAY), 147.81, 0.00, 147.81, 'CANCELADA'),
  (NULL, 2, 1, DATE_SUB(NOW(), INTERVAL 1 HOUR), 43.50, 0.00, 43.50, 'CONCLUIDA');

INSERT INTO itens_venda (venda_id, produto_id, quantidade, preco_unitario, desconto_percentual, subtotal) VALUES
  (1, 1, 2, 24.90, 10.00, 44.82),
  (1, 7, 5, 1.50, 10.00, 6.75),
  (1, 10, 2, 2.20, 0.00, 4.40),
  (2, 18, 2, 32.90, 0.00, 65.80),
  (2, 5, 4, 2.50, 0.00, 10.00),
  (3, 21, 1, 54.90, 0.00, 54.90),
  (3, 22, 1, 29.90, 15.00, 25.41),
  (3, 24, 2, 12.90, 15.00, 21.93),
  (4, 25, 1, 799.00, 0.00, 799.00),
  (4, 26, 2, 69.90, 0.00, 139.80),
  (4, 27, 1, 84.90, 0.00, 84.90),
  (5, 1, 1, 24.90, 10.00, 22.41),
  (5, 2, 1, 12.90, 10.00, 11.61),
  (5, 31, 2, 19.90, 10.00, 35.82),
  (5, 32, 1, 13.90, 0.00, 13.90),
  (6, 15, 1, 119.90, 10.00, 107.91),
  (6, 3, 3, 7.50, 0.00, 22.50),
  (6, 6, 2, 6.90, 0.00, 13.80),
  (7, 29, 1, 44.90, 0.00, 44.90),
  (7, 30, 1, 54.90, 0.00, 54.90),
  (7, 33, 5, 5.50, 0.00, 27.50),
  (8, 7, 10, 1.50, 10.00, 13.50),
  (8, 8, 3, 4.90, 0.00, 14.70),
  (8, 14, 1, 9.90, 0.00, 9.90),
  (9, 18, 1, 32.90, 0.00, 32.90),
  (9, 20, 2, 7.90, 0.00, 15.80),
  (9, 23, 1, 64.90, 15.00, 55.17),
  (10, 15, 1, 119.90, 10.00, 107.91),
  (10, 4, 1, 39.90, 0.00, 39.90),
  (11, 6, 3, 6.90, 0.00, 20.70),
  (11, 11, 2, 3.90, 0.00, 7.80),
  (11, 3, 2, 7.50, 0.00, 15.00);

INSERT INTO movimentacoes_estoque (produto_id, tipo, quantidade, motivo, usuario_id, venda_id, pedido_compra_id, data_hora) VALUES
  (1, 'ENTRADA', 80, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (2, 'ENTRADA', 60, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (3, 'ENTRADA', 100, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (4, 'ENTRADA', 25, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (5, 'ENTRADA', 300, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (6, 'ENTRADA', 120, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (7, 'ENTRADA', 400, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (8, 'ENTRADA', 90, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (9, 'ENTRADA', 45, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (10, 'ENTRADA', 200, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (11, 'ENTRADA', 150, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (12, 'ENTRADA', 120, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (13, 'ENTRADA', 100, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (14, 'ENTRADA', 60, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (15, 'ENTRADA', 18, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (16, 'ENTRADA', 35, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (17, 'ENTRADA', 70, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (18, 'ENTRADA', 150, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (19, 'ENTRADA', 200, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (20, 'ENTRADA', 80, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (21, 'ENTRADA', 40, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (22, 'ENTRADA', 35, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (23, 'ENTRADA', 22, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (24, 'ENTRADA', 6, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (25, 'ENTRADA', 8, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (26, 'ENTRADA', 5, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (27, 'ENTRADA', 25, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (28, 'ENTRADA', 40, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (29, 'ENTRADA', 30, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (30, 'ENTRADA', 12, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (31, 'ENTRADA', 70, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (32, 'ENTRADA', 50, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (33, 'ENTRADA', 8, 'Estoque inicial', 1, NULL, NULL, DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (21, 'ENTRADA', 10, 'Recebimento do pedido de compra #1', 3, NULL, 1, DATE_SUB(NOW(), INTERVAL 18 DAY)),
  (22, 'ENTRADA', 10, 'Recebimento do pedido de compra #1', 3, NULL, 1, DATE_SUB(NOW(), INTERVAL 18 DAY)),
  (27, 'ENTRADA', 10, 'Recebimento do pedido de compra #1', 3, NULL, 1, DATE_SUB(NOW(), INTERVAL 18 DAY)),
  (1, 'SAIDA', 2, 'Venda #1', 2, 1, NULL, DATE_SUB(NOW(), INTERVAL 9 DAY)),
  (7, 'SAIDA', 5, 'Venda #1', 2, 1, NULL, DATE_SUB(NOW(), INTERVAL 9 DAY)),
  (10, 'SAIDA', 2, 'Venda #1', 2, 1, NULL, DATE_SUB(NOW(), INTERVAL 9 DAY)),
  (18, 'SAIDA', 2, 'Venda #2', 2, 2, NULL, DATE_SUB(NOW(), INTERVAL 8 DAY)),
  (5, 'SAIDA', 4, 'Venda #2', 2, 2, NULL, DATE_SUB(NOW(), INTERVAL 8 DAY)),
  (21, 'SAIDA', 1, 'Venda #3', 1, 3, NULL, DATE_SUB(NOW(), INTERVAL 7 DAY)),
  (22, 'SAIDA', 1, 'Venda #3', 1, 3, NULL, DATE_SUB(NOW(), INTERVAL 7 DAY)),
  (24, 'SAIDA', 2, 'Venda #3', 1, 3, NULL, DATE_SUB(NOW(), INTERVAL 7 DAY)),
  (25, 'SAIDA', 1, 'Venda #4', 2, 4, NULL, DATE_SUB(NOW(), INTERVAL 5 DAY)),
  (26, 'SAIDA', 2, 'Venda #4', 2, 4, NULL, DATE_SUB(NOW(), INTERVAL 5 DAY)),
  (27, 'SAIDA', 1, 'Venda #4', 2, 4, NULL, DATE_SUB(NOW(), INTERVAL 5 DAY)),
  (1, 'SAIDA', 1, 'Venda #5', 2, 5, NULL, DATE_SUB(NOW(), INTERVAL 4 DAY)),
  (2, 'SAIDA', 1, 'Venda #5', 2, 5, NULL, DATE_SUB(NOW(), INTERVAL 4 DAY)),
  (31, 'SAIDA', 2, 'Venda #5', 2, 5, NULL, DATE_SUB(NOW(), INTERVAL 4 DAY)),
  (32, 'SAIDA', 1, 'Venda #5', 2, 5, NULL, DATE_SUB(NOW(), INTERVAL 4 DAY)),
  (15, 'SAIDA', 1, 'Venda #6', 1, 6, NULL, DATE_SUB(NOW(), INTERVAL 3 DAY)),
  (3, 'SAIDA', 3, 'Venda #6', 1, 6, NULL, DATE_SUB(NOW(), INTERVAL 3 DAY)),
  (6, 'SAIDA', 2, 'Venda #6', 1, 6, NULL, DATE_SUB(NOW(), INTERVAL 3 DAY)),
  (29, 'SAIDA', 1, 'Venda #7', 2, 7, NULL, DATE_SUB(NOW(), INTERVAL 2 DAY)),
  (30, 'SAIDA', 1, 'Venda #7', 2, 7, NULL, DATE_SUB(NOW(), INTERVAL 2 DAY)),
  (33, 'SAIDA', 5, 'Venda #7', 2, 7, NULL, DATE_SUB(NOW(), INTERVAL 2 DAY)),
  (7, 'SAIDA', 10, 'Venda #8', 2, 8, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
  (8, 'SAIDA', 3, 'Venda #8', 2, 8, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
  (14, 'SAIDA', 1, 'Venda #8', 2, 8, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
  (18, 'SAIDA', 1, 'Venda #9', 1, 9, NULL, DATE_SUB(NOW(), INTERVAL 3 HOUR)),
  (20, 'SAIDA', 2, 'Venda #9', 1, 9, NULL, DATE_SUB(NOW(), INTERVAL 3 HOUR)),
  (23, 'SAIDA', 1, 'Venda #9', 1, 9, NULL, DATE_SUB(NOW(), INTERVAL 3 HOUR)),
  (15, 'SAIDA', 1, 'Venda #10', 2, 10, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
  (15, 'ENTRADA', 1, 'Cancelamento da venda #10', 1, 10, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
  (4, 'SAIDA', 1, 'Venda #10', 2, 10, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
  (4, 'ENTRADA', 1, 'Cancelamento da venda #10', 1, 10, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
  (6, 'SAIDA', 3, 'Venda #11', 2, 11, NULL, DATE_SUB(NOW(), INTERVAL 1 HOUR)),
  (11, 'SAIDA', 2, 'Venda #11', 2, 11, NULL, DATE_SUB(NOW(), INTERVAL 1 HOUR)),
  (3, 'SAIDA', 2, 'Venda #11', 2, 11, NULL, DATE_SUB(NOW(), INTERVAL 1 HOUR));

INSERT INTO auditoria (usuario_id, acao, tabela, registro_id, detalhes, data_hora) VALUES
  (1, 'LOGIN', 'usuarios', 1, 'Login realizado com sucesso', DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (1, 'INSERT', 'produtos', 1, 'Carga inicial do catálogo', DATE_SUB(NOW(), INTERVAL 30 DAY)),
  (2, 'INSERT', 'vendas', 1, 'Venda registrada', DATE_SUB(NOW(), INTERVAL 9 DAY)),
  (1, 'UPDATE', 'vendas', 10, 'Venda cancelada e estoque estornado', DATE_SUB(NOW(), INTERVAL 1 DAY));


-- Conferências úteis:
-- SELECT * FROM vw_estoque_baixo;
-- SELECT * FROM vw_vendas_detalhadas ORDER BY data_venda DESC;
