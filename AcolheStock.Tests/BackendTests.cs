using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AcolheStock.Data;
using AcolheStock.DTOs;
using AcolheStock.Models;
using AcolheStock.Services;
using Xunit;

namespace AcolheStock.Tests
{
    public class BackendTests : IDisposable
    {
        private readonly string _testDbPath;
        private readonly AppDbContext _context;
        private readonly ItemService _itemService;
        private readonly EstoqueService _estoqueService;
        private readonly AlertaService _alertaService;

        public BackendTests()
        {
            // Cria um arquivo SQLite temporário e isolado para cada execução de teste
            _testDbPath = Path.Combine(Path.GetTempPath(), $"acolhestock_test_{Guid.NewGuid():N}.db");
            _context = new AppDbContext(_testDbPath);
            _context.Database.EnsureCreated();

            _itemService = new ItemService(_context);
            _estoqueService = new EstoqueService(_context);
            _alertaService = new AlertaService(_context);
        }

        public void Dispose()
        {
            _context.Dispose();
            try
            {
                if (File.Exists(_testDbPath))
                {
                    File.Delete(_testDbPath);
                }
            }
            catch
            {
                // Silencia caso o arquivo ainda esteja liberando o lock do SQLite no Windows
            }
        }

        [Fact]
        public async Task InicializacaoEBanco_DeveCriarTabelasESemearDadosComSucesso()
        {
            // Arrange
            var dbPathSeed = Path.Combine(Path.GetTempPath(), $"acolhe_seed_{Guid.NewGuid():N}.db");
            using var contextSeed = new AppDbContext(dbPathSeed);

            // Act
            await DbInitializer.InicializarBancoAsync(contextSeed, semearDadosIniciais: true);

            // Assert
            var totalItens = contextSeed.Itens.Count();
            var totalMovs = contextSeed.Movimentacoes.Count();

            Assert.True(totalItens >= 5, "Deveria ter semeado pelo menos 5 itens de exemplo.");
            Assert.True(totalMovs >= 3, "Deveria ter registrado movimentações de exemplo.");

            // Limpeza
            try { File.Delete(dbPathSeed); } catch { }
        }

        [Fact]
        public async Task CadastrarItem_ComSaldoInicial_DeveGerarMovimentacaoEntrada()
        {
            // Arrange
            var item = new Item
            {
                Nome = "Leite em Pó",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Pacote",
                QuantidadeAtual = 20,
                EstoqueMinimo = 5,
                DataValidade = DateTime.Today.AddMonths(6)
            };

            // Act
            var itemCriado = await _itemService.CadastrarItemAsync(item);
            var historico = await _estoqueService.ObterHistoricoAsync(new MovimentacaoFiltro { ItemId = itemCriado.Id });

            // Assert
            Assert.True(itemCriado.Id > 0);
            Assert.Single(historico);
            Assert.Equal(TipoMovimentacao.Entrada, historico.First().Tipo);
            Assert.Equal(20, historico.First().Quantidade);
        }

        [Fact]
        public async Task RegistrarEntrada_DeveAumentarSaldoEGravadorMovimentacao()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Paracetamol 750mg",
                Categoria = CategoriaItem.Medicamento,
                UnidadeMedida = "Caixa",
                QuantidadeAtual = 10,
                EstoqueMinimo = 5
            });

            // Act
            var mov = await _estoqueService.RegistrarEntradaAsync(
                itemId: item.Id,
                quantidade: 15,
                origemDoador: "Farmácia Solidária",
                motivo: "Campanha de Saúde Comunitária",
                responsavel: "Carlos Voluntário",
                lote: "LOTE-2026-A"
            );

            var itemAtualizado = await _itemService.ObterPorIdAsync(item.Id);

            // Assert
            Assert.NotNull(itemAtualizado);
            Assert.Equal(25, itemAtualizado.QuantidadeAtual); // 10 inicial + 15 entrada
            Assert.Equal("LOTE-2026-A", itemAtualizado.Lote);
            Assert.Equal(TipoMovimentacao.Entrada, mov.Tipo);
            Assert.Equal("Farmácia Solidária", mov.OrigemDestino);
        }

        [Fact]
        public async Task RegistrarSaida_ComEstoqueSuficiente_DeveDiminuirSaldo()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Cobertor Casal",
                Categoria = CategoriaItem.Roupa,
                UnidadeMedida = "Peça",
                QuantidadeAtual = 30,
                EstoqueMinimo = 10
            });

            // Act
            var mov = await _estoqueService.RegistrarSaidaAsync(
                itemId: item.Id,
                quantidade: 8,
                destinoBeneficiario: "Família Santos",
                motivo: "Apoio a desabrigados do temporal",
                responsavel: "Assistente Social Ana"
            );

            var itemAtualizado = await _itemService.ObterPorIdAsync(item.Id);

            // Assert
            Assert.NotNull(itemAtualizado);
            Assert.Equal(22, itemAtualizado.QuantidadeAtual); // 30 - 8 = 22
            Assert.Equal(TipoMovimentacao.Saida, mov.Tipo);
            Assert.Equal("Família Santos", mov.OrigemDestino);
        }

        [Fact]
        public async Task RegistrarSaida_ComEstoqueInsuficiente_DeveLancarExcecao()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Sabonete Líquido",
                Categoria = CategoriaItem.Higiene,
                UnidadeMedida = "Frasco",
                QuantidadeAtual = 5,
                EstoqueMinimo = 2
            });

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _estoqueService.RegistrarSaidaAsync(
                    itemId: item.Id,
                    quantidade: 10, // Maior que os 5 disponíveis
                    destinoBeneficiario: "Ala Infantil",
                    motivo: "Distribuição"
                )
            );

            Assert.Contains("Saldo insuficiente", ex.Message);
        }

        [Fact]
        public async Task RegistrarDescarte_DeveReduzirEstoqueComTipoDescarte()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Iogurte Natural",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Pote",
                QuantidadeAtual = 12,
                EstoqueMinimo = 5
            });

            // Act
            var mov = await _estoqueService.RegistrarDescarteAsync(
                itemId: item.Id,
                quantidade: 4,
                motivo: "Embalagem danificada no transporte",
                responsavel: "João Almoxarife"
            );

            var itemAtualizado = await _itemService.ObterPorIdAsync(item.Id);

            // Assert
            Assert.NotNull(itemAtualizado);
            Assert.Equal(8, itemAtualizado.QuantidadeAtual);
            Assert.Equal(TipoMovimentacao.Descarte, mov.Tipo);
        }

        [Fact]
        public async Task Alertas_DeveIdentificarProdutosVencidos()
        {
            // Arrange: Cadastra item vencido há 5 dias
            await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Xarope Pediátrico Vencido",
                Categoria = CategoriaItem.Medicamento,
                UnidadeMedida = "Frasco",
                QuantidadeAtual = 3,
                EstoqueMinimo = 5,
                DataValidade = DateTime.Today.AddDays(-5)
            });

            // Act
            var alertas = await _alertaService.ObterAlertasValidadeAsync();

            // Assert
            var alertaVencido = alertas.FirstOrDefault(a => a.Tipo == TipoAlerta.ValidadeVencida);
            Assert.NotNull(alertaVencido);
            Assert.Equal(NivelAlerta.Critico, alertaVencido.Nivel);
            Assert.Contains("PRODUTO VENCIDO", alertaVencido.Mensagem);
            Assert.True(alertaVencido.DiasParaVencer < 0);
        }

        [Fact]
        public async Task Alertas_DeveIdentificarValidadeProxima()
        {
            // Arrange: Cadastra item que vence em 10 dias
            await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Pão de Forma Integral",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Pacote",
                QuantidadeAtual = 15,
                EstoqueMinimo = 5,
                DataValidade = DateTime.Today.AddDays(10)
            });

            // Act
            var alertas = await _alertaService.ObterAlertasValidadeAsync(diasAlertaValidade: 30);

            // Assert
            var alertaProximo = alertas.FirstOrDefault(a => a.Tipo == TipoAlerta.ValidadeProxima && a.ItemNome.Contains("Pão"));
            Assert.NotNull(alertaProximo);
            Assert.Equal(10, alertaProximo.DiasParaVencer);
            Assert.Equal(NivelAlerta.Atencao, alertaProximo.Nivel);
        }

        [Fact]
        public async Task Alertas_DeveIdentificarEstoqueBaixoEZerado()
        {
            // Arrange: 1 item com estoque baixo e 1 com estoque zerado
            var itemBaixo = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Óleo de Soja 900ml",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Garrafa",
                QuantidadeAtual = 3,
                EstoqueMinimo = 10
            });

            var itemZerado = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Fralda Geriátrica G",
                Categoria = CategoriaItem.Higiene,
                UnidadeMedida = "Pacote",
                QuantidadeAtual = 0,
                EstoqueMinimo = 5
            });

            // Act
            var alertas = await _alertaService.ObterAlertasEstoqueBaixoAsync();

            // Assert
            var alertaBaixo = alertas.FirstOrDefault(a => a.ItemId == itemBaixo.Id);
            var alertaZerado = alertas.FirstOrDefault(a => a.ItemId == itemZerado.Id);

            Assert.NotNull(alertaBaixo);
            Assert.Equal(NivelAlerta.Atencao, alertaBaixo.Nivel);
            Assert.Contains("ESTOQUE BAIXO", alertaBaixo.Mensagem);

            Assert.NotNull(alertaZerado);
            Assert.Equal(NivelAlerta.Critico, alertaZerado.Nivel);
            Assert.Contains("ESTOQUE ZERADO", alertaZerado.Mensagem);
        }

        [Fact]
        public async Task ResumoDashboard_DeveCalcularMetricasCorretamente()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Feijão Carioca 1kg",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Pacote",
                QuantidadeAtual = 10,
                EstoqueMinimo = 20 // estoque baixo
            });

            await _estoqueService.RegistrarEntradaAsync(item.Id, 20, "Doador X", "Entrada Mês");
            await _estoqueService.RegistrarSaidaAsync(item.Id, 5, "Beneficiário Y", "Saída Mês");

            // Act
            var resumo = await _alertaService.ObterResumoDashboardAsync();

            // Assert
            Assert.True(resumo.TotalItensCadastrados >= 1);
            Assert.True(resumo.TotalEntradasMesAtual >= 20);
            Assert.True(resumo.TotalSaidasMesAtual >= 5);
            Assert.True(resumo.TotalMovimentacoesMesAtual >= 2);
        }

        [Fact]
        public async Task BackupERestauracao_DeveCriarBackupERestaurarComSucesso()
        {
            // Arrange
            var dbOriginal = Path.Combine(Path.GetTempPath(), $"orig_{Guid.NewGuid():N}.db");
            var pastaBackup = Path.Combine(Path.GetTempPath(), $"backup_{Guid.NewGuid():N}");

            try
            {
                using (var ctx = new AppDbContext(dbOriginal))
                {
                    await DbInitializer.InicializarBancoAsync(ctx, semearDadosIniciais: true);
                }

                var backupService = new BackupService(dbOriginal);

                // Act 1: Criar Backup
                string arquivoBackup = await backupService.CriarBackupAsync(pastaBackup);
                Assert.True(File.Exists(arquivoBackup), "Arquivo de backup deveria ter sido criado.");

                // Modifica o banco original (remove todos os itens)
                using (var ctx = new AppDbContext(dbOriginal))
                {
                    ctx.Movimentacoes.RemoveRange(ctx.Movimentacoes);
                    ctx.Itens.RemoveRange(ctx.Itens);
                    await ctx.SaveChangesAsync();
                    Assert.Equal(0, ctx.Itens.Count());
                }

                // Act 2: Restaurar Backup
                await backupService.RestaurarBackupAsync(arquivoBackup);

                // Assert
                using (var ctx = new AppDbContext(dbOriginal))
                {
                    Assert.True(ctx.Itens.Count() >= 5, "Banco restaurado deve conter os itens originais.");
                }
            }
            finally
            {
                try { File.Delete(dbOriginal); } catch { }
                try { if (Directory.Exists(pastaBackup)) Directory.Delete(pastaBackup, true); } catch { }
            }
        }

        [Fact]
        public async Task ExportarRelatorios_DeveGerarArquivosCsvValidos()
        {
            // Arrange
            var relatorioService = new RelatorioService(_itemService, _estoqueService, _alertaService);

            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Agasalho Teste Exportação",
                Categoria = CategoriaItem.Roupa,
                UnidadeMedida = "Peça",
                QuantidadeAtual = 10,
                EstoqueMinimo = 2
            });

            await _estoqueService.RegistrarEntradaAsync(item.Id, 5, "Doador Teste", "Doação de Inverno");

            string arqInventario = Path.Combine(Path.GetTempPath(), $"inv_{Guid.NewGuid():N}.csv");
            string arqMov = Path.Combine(Path.GetTempPath(), $"mov_{Guid.NewGuid():N}.csv");
            string arqAlertas = Path.Combine(Path.GetTempPath(), $"alert_{Guid.NewGuid():N}.csv");

            try
            {
                // Act
                await relatorioService.ExportarInventarioCsvAsync(arqInventario);
                await relatorioService.ExportarMovimentacoesCsvAsync(arqMov);
                await relatorioService.ExportarAlertasCsvAsync(arqAlertas);

                // Assert
                Assert.True(File.Exists(arqInventario));
                Assert.True(File.Exists(arqMov));
                Assert.True(File.Exists(arqAlertas));

                string conteudoInv = await File.ReadAllTextAsync(arqInventario);
                Assert.Contains("Agasalho Teste Exportação", conteudoInv);

                string conteudoMov = await File.ReadAllTextAsync(arqMov);
                Assert.Contains("Doação de Inverno", conteudoMov);
            }
            finally
            {
                try { File.Delete(arqInventario); } catch { }
                try { File.Delete(arqMov); } catch { }
                try { File.Delete(arqAlertas); } catch { }
            }
        }
    }
}

