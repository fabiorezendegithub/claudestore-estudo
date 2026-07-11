-- Seed data for ClaudeStore (PostgreSQL)
-- Run after migrations have created the schema

INSERT INTO "Category" ("Title", "Description", "UserId", "CreatedAtUtc", "UpdateAtUtc")
VALUES
    ('Alimentação', 'Despesas com alimentos e bebidas', 'fabio@email.com', NOW(), NOW()),
    ('Saúde', 'Gastos com saúde e bem-estar', 'fabio@email.com', NOW(), NOW()),
    ('Transporte', 'Custos com transporte e veículos', 'fabio@email.com', NOW(), NOW()),
    ('Moradia', 'Despesas relacionadas à casa', 'fabio@email.com', NOW(), NOW()),
    ('Educação', 'Gastos com educação e cursos', 'fabio@email.com', NOW(), NOW()),
    ('Lazer', 'Despesas com atividades de lazer', 'fabio@email.com', NOW(), NOW()),
    ('Roupas', 'Gastos com vestuário', 'fabio@email.com', NOW(), NOW()),
    ('Investimentos', 'Investimentos e aplicações financeiras', 'fabio@email.com', NOW(), NOW()),
    ('Impostos', 'Pagamentos de impostos e taxas', 'fabio@email.com', NOW(), NOW()),
    ('Viagem', 'Despesas com viagens e turismo', 'fabio@email.com', NOW(), NOW()),
    ('Presentes', 'Gastos com presentes e doações', 'fabio@email.com', NOW(), NOW()),
    ('Beleza', 'Despesas com beleza e cuidados pessoais', 'fabio@email.com', NOW(), NOW()),
    ('Pets', 'Gastos com animais de estimação', 'fabio@email.com', NOW(), NOW()),
    ('Telefonia', 'Custos com telefonia e internet', 'fabio@email.com', NOW(), NOW()),
    ('Seguros', 'Pagamentos de seguros diversos', 'fabio@email.com', NOW(), NOW()),
    ('Saúde Mental', 'Despesas com psicologia e terapias', 'fabio@email.com', NOW(), NOW()),
    ('Fitness', 'Gastos com academia e atividades físicas', 'fabio@email.com', NOW(), NOW());

WITH dates AS (
    SELECT '2026-01-05T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Compra de supermercado', -300.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Alimentação';

WITH dates AS (
    SELECT '2026-01-10T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Mensalidade Academia', -89.99, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Fitness';

WITH dates AS (
    SELECT '2026-01-15T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Passagem de ônibus', -150.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Transporte';

WITH dates AS (
    SELECT '2026-01-20T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Livros para curso', -200.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Educação';

WITH dates AS (
    SELECT '2026-01-25T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Salário', 5000.00, 1, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Investimentos';

WITH dates AS (
    SELECT '2026-01-26T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Consulta médica', -250.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Saúde';

WITH dates AS (
    SELECT '2026-01-27T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Jantar fora', -120.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Lazer';

WITH dates AS (
    SELECT '2026-01-28T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Ração para cachorro', -75.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Pets';

WITH dates AS (
    SELECT '2026-01-29T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Pagamento de seguro de vida', -150.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Seguros';

WITH dates AS (
    SELECT '2026-02-02T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Mensalidade Netflix', -45.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Lazer';

WITH dates AS (
    SELECT '2026-02-06T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Roupa nova', -300.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Roupas';

WITH dates AS (
    SELECT '2026-02-11T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Conserto do carro', -800.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Transporte';

WITH dates AS (
    SELECT '2026-02-15T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Corte de cabelo', -50.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Beleza';

WITH dates AS (
    SELECT '2026-02-18T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Compra de livros', -120.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Educação';

WITH dates AS (
    SELECT '2026-02-20T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Reembolso de viagem', 1500.00, 1, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Viagem';

WITH dates AS (
    SELECT '2026-02-25T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Aluguel de fevereiro', -1500.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Moradia';

WITH dates AS (
    SELECT '2026-02-27T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'IPVA', -400.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Impostos';

WITH dates AS (
    SELECT '2026-02-28T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Consulta veterinária', -180.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Pets';

WITH dates AS (
    SELECT '2026-02-28T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Jantar de aniversário', -250.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Lazer';

WITH dates AS (
    SELECT '2026-03-01T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Salário Mensal', 5000.00, 1, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Investimentos';

WITH dates AS (
    SELECT '2026-03-02T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Conta de Luz', -120.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Moradia';

WITH dates AS (
    SELECT '2026-03-05T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Conta de Água', -80.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Moradia';

WITH dates AS (
    SELECT '2026-03-10T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Mensalidade Escolar', -600.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Educação';

WITH dates AS (
    SELECT '2026-03-12T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Compra de Roupas', -300.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Roupas';

WITH dates AS (
    SELECT '2026-03-15T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Compra de Suplementos', -200.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Saúde';

WITH dates AS (
    SELECT '2026-03-18T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Restaurante com a Família', -250.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Alimentação';

WITH dates AS (
    SELECT '2026-03-20T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Plano de Telefonia', -150.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Telefonia';

WITH dates AS (
    SELECT '2026-03-22T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Viagem de Fim de Semana', -800.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Viagem';

WITH dates AS (
    SELECT '2026-03-24T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Pagamento Seguro Carro', -400.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Seguros';

WITH dates AS (
    SELECT '2026-03-26T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Material de Arte', -150.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Lazer';

WITH dates AS (
    SELECT '2026-05-02T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Receita de Freelance', 2200.00, 1, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Investimentos';

WITH dates AS (
    SELECT '2026-05-05T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Conta de Internet', -89.99, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Telefonia';

WITH dates AS (
    SELECT '2026-05-07T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Despesa com Transporte', -160.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Transporte';

WITH dates AS (
    SELECT '2026-05-09T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Compra de Livros', -120.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Educação';

WITH dates AS (
    SELECT '2026-05-10T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Salário', 4000.00, 1, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Investimentos';

WITH dates AS (
    SELECT '2026-05-12T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Pagamento do Aluguel', -1500.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Moradia';

WITH dates AS (
    SELECT '2026-05-15T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Gastos com Jantar', -200.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Alimentação';

WITH dates AS (
    SELECT '2026-05-18T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Consulta Médica', -300.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Saúde';

WITH dates AS (
    SELECT '2026-05-20T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Ração para Pet', -75.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Pets';

WITH dates AS (
    SELECT '2026-05-22T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Presente de Aniversário', -150.00, 2, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Presentes';

WITH dates AS (
    SELECT '2026-07-09T00:00:00Z'::timestamptz AS d
)
INSERT INTO "Transaction" ("Title", "Amount", "Type", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId")
SELECT 'Bonificação', 1200.00, 1, dates.d, 'fabio@email.com', NOW(), NOW(), c."Id"
FROM "Category" c, dates WHERE c."Title" = 'Investimentos';