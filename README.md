# Sistema Gerenciador de Papelaria

Aplicação desktop para gestão de uma papelaria (estoque, vendas, compras, clientes, fornecedores, promoções e usuários), desenvolvida em **C# 12 Windows Forms (.NET 8)** com banco de dados **MySQL 8**.

> Trabalho individual de **Jhonatan Alves dos Santos** — Modelagem de banco de dados, MySQL, C#, Windows Forms, DAO, CRUD, controle de estoque, vendas, compras, relatórios, GitHub e documentação técnica.

## Objetivo do sistema

Centralizar a operação de uma papelaria (materiais escolares e de escritório, informática, livros, cadernos, canetas, impressoras e cartuchos): controlar o estoque, registrar vendas com baixa automática, gerenciar compras de fornecedores, clientes e usuários e acompanhar os resultados por relatórios e dashboard.

## Integrantes

| Nome completo | Participação |
|---|---|
| Jhonatan Alves dos Santos | Trabalho individual (modelagem, banco de dados, aplicação, documentação) |

## Funcionalidades

- Login com senhas armazenadas usando PBKDF2-HMAC-SHA256 e salt individual.
- Perfis de acesso: **Administrador**, **Vendedor** e **Estoquista**.
- CRUD completo de produtos, categorias, clientes, fornecedores e usuários, com pesquisa e filtros.
- Controle de estoque com saldo atual, estoque mínimo, alerta de estoque baixo e histórico de movimentações (entrada e saída).
- Vendas com carrinho, cálculo automático de subtotal/total, aplicação automática de promoções vigentes e **baixa automática no estoque** em transação.
- Cancelamento de vendas com **estorno automático** dos itens no estoque.
- Pedidos de compra a fornecedores, com entrada automática no estoque ao receber.
- Histórico e relatório de vendas (por período, por dia e produtos mais vendidos) com exportação CSV.
- Dashboard com indicadores, gráfico de vendas e registro de auditoria das operações.

### Diferenciais implementados

Dashboard com indicadores · gráfico de vendas · tema visual personalizado · controle de permissões por perfil · exportação para Excel (CSV) · sistema de promoções aplicadas automaticamente na venda · auditoria de operações.

## Tecnologias

| Item | Tecnologia / Recurso |
|---|---|
| Linguagem e plataforma | C# 12 / .NET 8 |
| Interface gráfica | Windows Forms |
| Banco de dados | MySQL 8.0.16 ou superior |
| Conector ADO.NET | MySql.Data 8.4.0 (NuGet) |
| Acesso a dados | SQL parametrizado e transações MySQL |
| Versionamento | Git / GitHub |

## Estrutura do projeto

```text
SistemaPapelaria/
├── SistemaPapelaria.sln
├── README.md
├── .editorconfig
├── .gitignore
├── sql/
│   └── papelaria.sql              <- script completo (17 tabelas, 3 views e massa de teste)
├── docs/
│   ├── Modelagem_Papelaria.pdf    <- MER, modelo físico, dicionário de dados e normalização
│   ├── PLANO_DE_TESTES.md         <- roteiro de validação funcional e SQL
│   ├── img/                       <- diagramas conceitual e físico (PNG e SVG)
│   └── screenshots/               <- capturas de tela do sistema
└── src/
    └── SistemaPapelaria/
        ├── Program.cs
        ├── SistemaPapelaria.csproj
        ├── appsettings.json       <- modelo sem senha real
        ├── Config/                <- configuração e criação da conexão MySQL
        ├── DAO/                   <- consultas, transações e persistência
        ├── Forms/                 <- telas Windows Forms
        ├── Models/                <- entidades e modelos de domínio
        ├── Util/                  <- validações, segurança, sessão, exportação e tema visual
        └── Componentes/           <- controles visuais reutilizáveis
```

### Organização em camadas

- **Forms:** interface e interação com o usuário.
- **Models:** entidades e objetos de domínio.
- **DAO:** comandos SQL parametrizados, transações e persistência.
- **Config:** leitura de configuração e criação da conexão MySQL.
- **Util:** validações, segurança, mensagens, tema e funções auxiliares.
- **Componentes:** controles visuais reutilizáveis.

## Banco de dados

O script `sql/papelaria.sql` define **17 tabelas** e **3 views**, todas com chaves primárias, chaves estrangeiras, índices e restrições de integridade (`UNIQUE`, `NOT NULL`, `CHECK`), além de dados de demonstração. A documentação detalhada está em [`docs/Modelagem_Papelaria.pdf`](docs/Modelagem_Papelaria.pdf).

### Modelo conceitual (MER)

![MER conceitual](docs/img/mer_conceitual.png)

### Modelo físico

![Modelo físico](docs/img/modelo_fisico.png)

### Relacionamentos N:N

| Entidades relacionadas | Tabela associativa | Atributos próprios | Chave primária |
|---|---|---|---|
| Venda × Produto | `itens_venda` | `quantidade`, `preco_unitario`, `desconto_percentual`, `subtotal` | `(venda_id, produto_id)` |
| Pedido de compra × Produto | `itens_pedido_compra` | `quantidade`, `preco_unitario` | `(pedido_id, produto_id)` |
| Fornecedor × Produto | `produto_fornecedor` | `preco_compra` | `(produto_id, fornecedor_id)` |
| Promoção × Produto | `promocao_produto` | *(nenhum)* | `(promocao_id, produto_id)` |

### Atenção antes de executar o SQL

> **Atenção:** o script `sql/papelaria.sql` executa `DROP DATABASE IF EXISTS papelaria;` e recria o banco do zero com dados de demonstração. **Não execute em banco que contenha dados reais ou que você deseja preservar.**

**Pelo MySQL Workbench:** abra `sql/papelaria.sql`, confira o aviso no topo do arquivo e execute o script completo.

**Pelo terminal:**

```bash
mysql -u root -p < sql/papelaria.sql
```

## Requisitos e execução

### Pré-requisitos

- Windows 10 ou 11 (Windows Forms é específico do Windows).
- Visual Studio 2022 (carga de trabalho **Desenvolvimento para desktop com .NET**) ou **.NET 8 SDK**.
- MySQL Server **8.0.16 ou superior** (necessário para as restrições `CHECK`).

### 1. Obter o projeto

No GitHub, use **Code → Download ZIP** e extraia, ou clone o repositório com `git clone` usando o endereço do repositório.

### 2. Criar o banco de dados

Execute o script `sql/papelaria.sql` conforme a seção **Atenção antes de executar o SQL** acima (Workbench ou terminal).

### 3. Configurar a conexão com MySQL

O arquivo `src/SistemaPapelaria/appsettings.json` é apenas um modelo e não deve receber a senha real.

1. Abra a pasta `src/SistemaPapelaria/`.
2. Crie nela um arquivo chamado `appsettings.Local.json` (já ignorado pelo `.gitignore`).
3. Cole o conteúdo abaixo e ajuste os dados do seu MySQL:

```json
{
  "ConnectionStrings": {
    "Papelaria": "Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=SUA_SENHA_AQUI;CharSet=utf8mb4;"
  }
}
```

### 4. Restaurar pacotes, compilar e executar

Pelo Visual Studio, abra `SistemaPapelaria.sln` e pressione **F5**. Pelo terminal (PowerShell), na raiz `SistemaPapelaria/`:

```powershell
dotnet restore .\src\SistemaPapelaria\SistemaPapelaria.csproj
dotnet build .\src\SistemaPapelaria\SistemaPapelaria.csproj -c Release
dotnet run --project .\src\SistemaPapelaria\SistemaPapelaria.csproj --no-build -c Release
```

Para gerar um executável publicado:

```powershell
dotnet publish .\src\SistemaPapelaria\SistemaPapelaria.csproj -c Release -o .\publish
```

### 5. Usuários de demonstração

| Login | Senha | Perfil | Escopo de acesso |
|---|---|---|---|
| `admin` | `admin123` | Administrador | Acesso total |
| `vendedor` | `vend123` | Vendedor | Clientes, consulta de produtos, vendas, histórico e relatórios |
| `estoquista` | `estq123` | Estoquista | Produtos, categorias, fornecedores, estoque e compras |

## Validação e diagramas

- Roteiro de validação funcional e de banco: [`docs/PLANO_DE_TESTES.md`](docs/PLANO_DE_TESTES.md).
- MER conceitual: [`docs/img/mer_conceitual.png`](docs/img/mer_conceitual.png) | [`docs/img/mer_conceitual.svg`](docs/img/mer_conceitual.svg)
- Modelo físico: [`docs/img/modelo_fisico.png`](docs/img/modelo_fisico.png) | [`docs/img/modelo_fisico.svg`](docs/img/modelo_fisico.svg)

## Capturas de tela

![Login](docs/screenshots/01_login.png)
![Dashboard](docs/screenshots/02_dashboard.png)
![Nova venda](docs/screenshots/03_venda.png)
![Produtos](docs/screenshots/04_produtos.png)
![Estoque](docs/screenshots/05_estoque.png)
![Relatório](docs/screenshots/06_relatorio.png)

## Autor e licença

Autor: **Jhonatan Alves dos Santos** — Projeto acadêmico.
