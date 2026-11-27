# Plano de testes — Sistema Gerenciador de Papelaria

Este roteiro deve ser executado em ambiente local (Windows + .NET 8 + MySQL 8). Marque cada caso somente depois de observar o resultado no sistema.

## 1. Preparação

- [ ] MySQL iniciado.
- [ ] Script `sql/papelaria.sql` executado em banco de teste vazio.
- [ ] `appsettings.Local.json` criado com credenciais locais.
- [ ] Solução aberta no Visual Studio e pacotes NuGet restaurados.
- [ ] Solução compilada sem erros.

## 2. Autenticação e permissões

| ID | Ação | Resultado esperado | OK |
|---|---|---|---|
| AUTH-01 | Entrar com `admin` / `admin123` | Acesso ao menu administrativo | [ ] |
| AUTH-02 | Entrar com `vendedor` / `vend123` | Acesso limitado às funções de vendedor | [ ] |
| AUTH-03 | Entrar com `estoquista` / `estq123` | Acesso limitado às funções de estoque e compras | [ ] |
| AUTH-04 | Informar senha incorreta | Login recusado sem abrir o sistema | [ ] |
| AUTH-05 | Tentar acessar função não permitida | Acesso bloqueado/ação indisponível | [ ] |

## 3. Cadastros

Executar para clientes, produtos, fornecedores, categorias e usuários, respeitando as permissões:

- [ ] Cadastrar um registro válido.
- [ ] Consultar e pesquisar o registro cadastrado.
- [ ] Editar um campo e confirmar a persistência.
- [ ] Excluir ou inativar um registro permitido.
- [ ] Tentar salvar campos obrigatórios vazios.
- [ ] Tentar repetir código, login ou documento único.
- [ ] Conferir mensagens de validação e ausência de duplicidade.

## 4. Estoque e compras

| ID | Ação | Resultado esperado | OK |
|---|---|---|---|
| EST-01 | Consultar saldo de um produto | Quantidade atual exibida | [ ] |
| EST-02 | Registrar entrada manual | Saldo aumenta e movimentação é registrada | [ ] |
| EST-03 | Registrar saída dentro do saldo | Saldo diminui e movimentação é registrada | [ ] |
| EST-04 | Tentar saída maior que o saldo | Operação recusada; saldo não fica negativo | [ ] |
| PC-01 | Criar pedido de compra com itens | Pedido salvo com total calculado | [ ] |
| PC-02 | Receber pedido aberto | Estoque aumenta e pedido passa a recebido | [ ] |
| PC-03 | Tentar receber novamente o mesmo pedido | Operação recusada ou sem duplicar entrada | [ ] |

## 5. Vendas

| ID | Ação | Resultado esperado | OK |
|---|---|---|---|
| VEN-01 | Adicionar produto ao carrinho | Item, quantidade e preço exibidos | [ ] |
| VEN-02 | Adicionar quantidade acima do estoque | Sistema impede a inclusão | [ ] |
| VEN-03 | Aplicar promoção vigente | Desconto de promoção refletido no item | [ ] |
| VEN-04 | Aplicar desconto geral válido | Total atualizado corretamente | [ ] |
| VEN-05 | Finalizar venda | Venda e itens gravados; estoque reduzido | [ ] |
| VEN-06 | Consultar histórico | Venda aparece com dados corretos | [ ] |
| VEN-07 | Cancelar venda concluída | Status cancelado e estoque estornado | [ ] |
| VEN-08 | Tentar cancelar venda já cancelada | Sistema impede estorno duplicado | [ ] |

## 6. Relatórios e auditoria

- [ ] Dashboard carrega os indicadores.
- [ ] Histórico filtra por período, cliente e status.
- [ ] Relatório apresenta totais compatíveis com as vendas concluídas.
- [ ] Exportação CSV gera arquivo legível.
- [ ] Operações relevantes aparecem na auditoria.

## 7. Conferência direta no MySQL

Após testar uma venda, conferir os registros:

```sql
SELECT * FROM vendas ORDER BY id DESC LIMIT 10;
SELECT * FROM itens_venda ORDER BY venda_id DESC LIMIT 20;
SELECT * FROM movimentacoes_estoque ORDER BY id DESC LIMIT 20;
SELECT * FROM vw_estoque_baixo;
SELECT * FROM vw_vendas_detalhadas ORDER BY data_venda DESC;
```

Para conferir o saldo de um produto:

```sql
SELECT p.id, p.codigo, p.nome, e.quantidade, e.estoque_minimo
FROM produtos p
JOIN estoque e ON e.produto_id = p.id
WHERE p.codigo = 'CODIGO_DO_PRODUTO';
```

## 8. Evidências para anexar ao trabalho

Salvar capturas de tela reais, com dados de demonstração, em `docs/screenshots/`:

1. Login.
2. Dashboard.
3. Cadastro/listagem de produtos.
4. Tela de estoque.
5. Tela de venda com carrinho.
6. Histórico ou relatório de vendas.

Não inclua senhas, dados pessoais reais ou informações privadas nas capturas.
