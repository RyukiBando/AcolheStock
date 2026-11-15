using System;
using System.Linq;
using System.Threading.Tasks;
using AcolheStock.Models;
using Microsoft.EntityFrameworkCore;

namespace AcolheStock.Data
{
    /// <summary>
    /// Utilitário para garantir a criação do banco de dados SQLite local
    /// e opcionalmente popular dados iniciais para testes/demonstração.
    /// </summary>
    public static class DbInitializer
    {
        /// <summary>
        /// Garante que o banco de dados e suas tabelas foram criados localmente.
        /// </summary>
        public static async Task InicializarBancoAsync(AppDbContext context, bool semearDadosIniciais = false)
        {
            // Cria o banco e as tabelas SQLite se ainda não existirem
            await context.Database.EnsureCreatedAsync();

            if (semearDadosIniciais && !await context.Itens.AnyAsync())
            {
                await SemearDadosExemploAsync(context);
            }
        }

        /// <summary>
        /// Popula o banco com itens e doações de exemplo para demonstrar
        /// as categorias (alimentos, roupas, medicamentos) e os alertas automáticos.
        /// </summary>
        private static async Task SemearDadosExemploAsync(AppDbContext context)
        {
            DateTime hoje = DateTime.Today;

            var itens = new[]
            {
                // Alimentos
                new Item
                {
                    Nome = "Arroz Branco Tipo 1 (5kg)",
                    Descricao = "Pacote de arroz agulhinha",
                    Categoria = CategoriaItem.Alimento,
                    UnidadeMedida = "Pacote",
                    QuantidadeAtual = 45,
                    EstoqueMinimo = 15,
                    DataValidade = hoje.AddMonths(8),
                    Lote = "LT-ARR-2026",
                    Localizacao = "Despensa - Prateleira A1",
                    DataCadastro = hoje.AddDays(-10)
                },
                new Item
                {
                    Nome = "Leite UHT Integral (1L)",
                    Descricao = "Caixa cartonada de leite",
                    Categoria = CategoriaItem.Alimento,
                    UnidadeMedida = "Litro",
                    QuantidadeAtual = 12,
                    EstoqueMinimo = 20, // Dispara alerta de estoque baixo!
                    DataValidade = hoje.AddDays(5), // Dispara alerta de validade próxima!
                    Lote = "LT-LEI-092",
                    Localizacao = "Despensa - Prateleira A2",
                    DataCadastro = hoje.AddDays(-20)
                },
                new Item
                {
                    Nome = "Iogurte de Frutas (170g)",
                    Descricao = "Pote individual de iogurte",
                    Categoria = CategoriaItem.Alimento,
                    UnidadeMedida = "Unidade",
                    QuantidadeAtual = 8,
                    EstoqueMinimo = 10,
                    DataValidade = hoje.AddDays(-2), // Dispara alerta de PRODUTO VENCIDO!
                    Lote = "LT-IOG-771",
                    Localizacao = "Geladeira 1",
                    DataCadastro = hoje.AddDays(-25)
                },

                // Medicamentos
                new Item
                {
                    Nome = "Paracetamol 500mg (20 comprimidos)",
                    Descricao = "Analgésico e antitérmico",
                    Categoria = CategoriaItem.Medicamento,
                    UnidadeMedida = "Caixa",
                    QuantidadeAtual = 30,
                    EstoqueMinimo = 10,
                    DataValidade = hoje.AddYears(1),
                    Lote = "MED-PAR-8821",
                    Localizacao = "Farmácia - Gaveta 3",
                    DataCadastro = hoje.AddDays(-30)
                },
                new Item
                {
                    Nome = "Dipirona Monoidratada 500mg/ml Gotas (20ml)",
                    Descricao = "Frasco gotejador",
                    Categoria = CategoriaItem.Medicamento,
                    UnidadeMedida = "Frasco",
                    QuantidadeAtual = 4,
                    EstoqueMinimo = 10, // Estoque baixo!
                    DataValidade = hoje.AddDays(15), // Validade próxima!
                    Lote = "MED-DIP-4410",
                    Localizacao = "Farmácia - Gaveta 2",
                    DataCadastro = hoje.AddDays(-15)
                },

                // Roupas
                new Item
                {
                    Nome = "Cobertor de Casal Antialérgico",
                    Descricao = "Cobertor térmico de microfibra",
                    Categoria = CategoriaItem.Roupa,
                    UnidadeMedida = "Peça",
                    QuantidadeAtual = 3,
                    EstoqueMinimo = 10, // Alerta de estoque baixo crítico!
                    DataValidade = null, // Roupa não tem validade
                    Localizacao = "Almoxarifado B - Gavetão 1",
                    DataCadastro = hoje.AddDays(-40)
                },
                new Item
                {
                    Nome = "Agasalho Infantil com Capuz (Tam 6)",
                    Descricao = "Moletom flanelado unissex",
                    Categoria = CategoriaItem.Roupa,
                    UnidadeMedida = "Peça",
                    QuantidadeAtual = 22,
                    EstoqueMinimo = 8,
                    DataValidade = null,
                    Localizacao = "Almoxarifado B - Prateleira Roupas Infantis",
                    DataCadastro = hoje.AddDays(-12)
                },

                // Higiene
                new Item
                {
                    Nome = "Sabonete em Barra Neutro (90g)",
                    Descricao = "Sabonete suave",
                    Categoria = CategoriaItem.Higiene,
                    UnidadeMedida = "Unidade",
                    QuantidadeAtual = 50,
                    EstoqueMinimo = 25,
                    DataValidade = hoje.AddYears(2),
                    Localizacao = "Depósito Higiene - Caixa 4",
                    DataCadastro = hoje.AddDays(-18)
                }
            };

            await context.Itens.AddRangeAsync(itens);
            await context.SaveChangesAsync();

            // Adiciona histórico de movimentações de exemplo
            var movimentacoes = new[]
            {
                new MovimentacaoEstoque
                {
                    ItemId = itens[0].Id,
                    Tipo = TipoMovimentacao.Entrada,
                    Quantidade = 50,
                    DataMovimentacao = hoje.AddDays(-10),
                    OrigemDestino = "Supermercado Bom Preço (Campanha Solidária)",
                    Motivo = "Doação de alimentos não perecíveis",
                    Responsavel = "Maria Silva (Voluntária)",
                    Observacao = "Recibo nº 2026/001"
                },
                new MovimentacaoEstoque
                {
                    ItemId = itens[0].Id,
                    Tipo = TipoMovimentacao.Saida,
                    Quantidade = 5,
                    DataMovimentacao = hoje.AddDays(-3),
                    OrigemDestino = "Família Sousa - Acolhidos",
                    Motivo = "Entrega de cesta emergencial",
                    Responsavel = "João Santos (Assistente Social)"
                },
                new MovimentacaoEstoque
                {
                    ItemId = itens[5].Id, // Cobertores
                    Tipo = TipoMovimentacao.Entrada,
                    Quantidade = 15,
                    DataMovimentacao = hoje.AddDays(-40),
                    OrigemDestino = "Campanha do Agasalho - Comunidade",
                    Motivo = "Doação para época de frio",
                    Responsavel = "Ana Paula (Coordenadora)"
                },
                new MovimentacaoEstoque
                {
                    ItemId = itens[5].Id,
                    Tipo = TipoMovimentacao.Saida,
                    Quantidade = 12,
                    DataMovimentacao = hoje.AddDays(-7),
                    OrigemDestino = "Dormitório Comunitário Ala Norte",
                    Motivo = "Distribuição para leitos do abrigo",
                    Responsavel = "Carlos Oliveira (Monitor)"
                }
            };

            await context.Movimentacoes.AddRangeAsync(movimentacoes);
            await context.SaveChangesAsync();
        }
    }
}

