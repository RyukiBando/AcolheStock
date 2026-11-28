using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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
    public class BackendConcurrencyAndEdgeCaseTests : IDisposable
    {
        private readonly string _testDbPath;
        private readonly AppDbContext _context;
        private readonly ItemService _itemService;
        private readonly EstoqueService _estoqueService;
        private readonly AlertaService _alertaService;

        public BackendConcurrencyAndEdgeCaseTests()
        {
            _testDbPath = Path.Combine(Path.GetTempPath(), $"acolhestock_edge_{Guid.NewGuid():N}.db");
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
                if (File.Exists(_testDbPath)) File.Delete(_testDbPath);
                if (File.Exists(_testDbPath + "-wal")) File.Delete(_testDbPath + "-wal");
                if (File.Exists(_testDbPath + "-shm")) File.Delete(_testDbPath + "-shm");
            }
            catch
            {
                // Ignora lock residual temporário no Windows
            }
        }

        [Fact]
        public async Task Concorrencia_SaidasSimultaneasDisputandoUltimoEstoque_NaoDevePermitirSaldoNegativo()
        {
            // Arrange: 10 unidades disponíveis, mas 15 solicitações simultâneas de 1 unidade em contextos isolados
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Cesta Básica Emergencial",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Unidade",
                QuantidadeAtual = 10,
                EstoqueMinimo = 2
            });

            int totalTentativas = 15;
            int sucessos = 0;
            var errosSaldo = new ConcurrentBag<Exception>();

            // Act
            var tasks = Enumerable.Range(1, totalTentativas).Select(i => Task.Run(async () =>
            {
                using var ctx = new AppDbContext(_testDbPath);
                var service = new EstoqueService(ctx);

                try
                {
                    await service.RegistrarSaidaAsync(
                        itemId: item.Id,
                        quantidade: 1,
                        destinoBeneficiario: $"Família {i}",
                        motivo: "Distribuição simultânea");

                    System.Threading.Interlocked.Increment(ref sucessos);
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("Saldo insuficiente"))
                {
                    errosSaldo.Add(ex);
                }
            }));

            await Task.WhenAll(tasks);

            // Assert
            using var verifyCtx = new AppDbContext(_testDbPath);
            var itemFinal = await verifyCtx.Itens.FindAsync(item.Id);
            var saidasRegistradas = verifyCtx.Movimentacoes
                .Count(m => m.ItemId == item.Id && m.Tipo == TipoMovimentacao.Saida);

            Assert.Equal(10, sucessos);
            Assert.Equal(5, errosSaldo.Count);
            Assert.NotNull(itemFinal);
            Assert.Equal(0m, itemFinal!.QuantidadeAtual);
            Assert.Equal(10, saidasRegistradas);
            Assert.Equal(11, itemFinal.Versao); // 1 inicial + 10 saídas
        }

        [Fact]
        public async Task Concorrencia_EntradasSaidasDescartesMistosSimultaneos_DeveManterSaldoExato()
        {
            // Arrange: Saldo inicial 100
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Arroz Integral 1kg",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Pacote",
                QuantidadeAtual = 100,
                EstoqueMinimo = 10
            });

            var operacoes = new List<Task>();

            // 6 entradas de +10 (+60)
            for (int i = 0; i < 6; i++)
            {
                operacoes.Add(Task.Run(async () =>
                {
                    using var ctx = new AppDbContext(_testDbPath);
                    var svc = new EstoqueService(ctx);
                    await svc.RegistrarEntradaAsync(item.Id, 10, "Doador", "Lote extra");
                }));
            }

            // 6 saídas de -5 (-30)
            for (int i = 0; i < 6; i++)
            {
                operacoes.Add(Task.Run(async () =>
                {
                    using var ctx = new AppDbContext(_testDbPath);
                    var svc = new EstoqueService(ctx);
                    await svc.RegistrarSaidaAsync(item.Id, 5, "Beneficiário", "Entrega");
                }));
            }

            // 3 descartes de -4 (-12)
            for (int i = 0; i < 3; i++)
            {
                operacoes.Add(Task.Run(async () =>
                {
                    using var ctx = new AppDbContext(_testDbPath);
                    var svc = new EstoqueService(ctx);
                    await svc.RegistrarDescarteAsync(item.Id, 4, "Embalagem rasgada");
                }));
            }

            // Act
            await Task.WhenAll(operacoes);

            // Assert: 100 + 60 - 30 - 12 = 118
            using var verifyCtx = new AppDbContext(_testDbPath);
            var itemFinal = await verifyCtx.Itens.FindAsync(item.Id);
            var totalMovs = verifyCtx.Movimentacoes.Count(m => m.ItemId == item.Id);

            Assert.NotNull(itemFinal);
            Assert.Equal(118m, itemFinal!.QuantidadeAtual);
            Assert.Equal(16, totalMovs); // 1 inicial + 15 movimentações
            Assert.Equal(16, itemFinal.Versao);
        }

        [Fact]
        public async Task Concorrencia_InicializacaoESemeaduraSimultanea_NaoDeveDuplicarDados()
        {
            // Arrange
            string dbSeedConcorrente = Path.Combine(Path.GetTempPath(), $"acolhe_seed_race_{Guid.NewGuid():N}.db");

            try
            {
                // Act: 8 threads tentam criar e semear o mesmo banco ao mesmo tempo
                var tasks = Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
                {
                    using var ctx = new AppDbContext(dbSeedConcorrente);
                    await DbInitializer.InicializarBancoAsync(ctx, semearDadosIniciais: true);
                }));

                await Task.WhenAll(tasks);

                // Assert: deve conter exatamente os 8 itens e 4 movimentações da carga inicial, sem duplicatas
                using var verifyCtx = new AppDbContext(dbSeedConcorrente);
                Assert.Equal(8, verifyCtx.Itens.Count());
                Assert.Equal(4, verifyCtx.Movimentacoes.Count());
            }
            finally
            {
                try { File.Delete(dbSeedConcorrente); } catch { }
                try { File.Delete(dbSeedConcorrente + "-wal"); } catch { }
                try { File.Delete(dbSeedConcorrente + "-shm"); } catch { }
            }
        }

        [Fact]
        public async Task Concorrencia_BackupsSimultaneosERestauracaoComPoolAtivo_DeveFuncionarSemLock()
        {
            // Arrange
            var dbOrig = Path.Combine(Path.GetTempPath(), $"acolhe_bkp_race_{Guid.NewGuid():N}.db");
            var pastaBkp = Path.Combine(Path.GetTempPath(), $"bkp_dir_{Guid.NewGuid():N}");

            try
            {
                using (var ctx = new AppDbContext(dbOrig))
                {
                    await DbInitializer.InicializarBancoAsync(ctx, semearDadosIniciais: true);
                }

                var backupService = new BackupService(dbOrig);

                // Act 1: 5 backups disparados em paralelo
                var tarefasBackup = Enumerable.Range(0, 5)
                    .Select(_ => Task.Run(() => backupService.CriarBackupAsync(pastaBkp)));
                var arquivosGerados = await Task.WhenAll(tarefasBackup);

                Assert.All(arquivosGerados, arq => Assert.True(File.Exists(arq)));

                // Apaga dados e força leitura no pool antes de restaurar
                using (var ctx = new AppDbContext(dbOrig))
                {
                    ctx.Movimentacoes.RemoveRange(ctx.Movimentacoes);
                    ctx.Itens.RemoveRange(ctx.Itens);
                    await ctx.SaveChangesAsync();
                    Assert.Empty(ctx.Itens.ToList());
                }

                // Act 2: Restaura enquanto o pool ainda possui conexões recentes
                await backupService.RestaurarBackupAsync(arquivosGerados.Last());

                // Assert
                using var ctxRestaurado = new AppDbContext(dbOrig);
                Assert.Equal(8, ctxRestaurado.Itens.Count());
            }
            finally
            {
                try { File.Delete(dbOrig); } catch { }
                try { File.Delete(dbOrig + "-wal"); } catch { }
                try { File.Delete(dbOrig + "-shm"); } catch { }
                try { if (Directory.Exists(pastaBkp)) Directory.Delete(pastaBkp, true); } catch { }
            }
        }

        [Fact]
        public async Task EdgeCase_QuantidadesDecimaisFracionarias_DeveCalcularSemErroDePrecisao()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Feijão Preto a Granel",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "KG",
                QuantidadeAtual = 2.50m,
                EstoqueMinimo = 1.00m
            });

            // Act
            await _estoqueService.RegistrarEntradaAsync(item.Id, 1.75m, "Doador Granel", "Doação pesada");
            await _estoqueService.RegistrarSaidaAsync(item.Id, 4.25m, "Cozinha Comunitária", "Preparo almoço");

            var atualizado = await _itemService.ObterPorIdAsync(item.Id);
            var alertas = await _alertaService.ObterAlertasEstoqueBaixoAsync();

            // Assert: 2.50 + 1.75 - 4.25 = 0.00 exato
            Assert.NotNull(atualizado);
            Assert.Equal(0.00m, atualizado!.QuantidadeAtual);
            Assert.Contains(alertas, a => a.ItemId == item.Id && a.Nivel == NivelAlerta.Critico && a.Mensagem.Contains("ESTOQUE ZERADO"));
        }

        [Fact]
        public async Task EdgeCase_ItemVencidoComEstoqueZerado_NaoDeveGerarAlertaDeVencido()
        {
            // Arrange: Produto com validade passada, mas já sem saldo físico
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Leite Fermentado",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Unidade",
                QuantidadeAtual = 0,
                EstoqueMinimo = 5,
                DataValidade = DateTime.Today.AddDays(-10)
            });

            // Act
            var alertasValidade = await _alertaService.ObterAlertasValidadeAsync();
            var alertasEstoque = await _alertaService.ObterAlertasEstoqueBaixoAsync();

            // Assert: Não há o que descartar, então não alerta vencimento; apenas estoque zerado
            Assert.DoesNotContain(alertasValidade, a => a.ItemId == item.Id);
            Assert.Contains(alertasEstoque, a => a.ItemId == item.Id && a.Tipo == TipoAlerta.EstoqueBaixo);
        }

        [Fact]
        public async Task EdgeCase_LimitesExatosDeValidade_Hoje7DiasE8Dias_DeveClassificarCriticidadeCorretamente()
        {
            // Arrange
            var venceHoje = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Item Vence Hoje",
                Categoria = CategoriaItem.Alimento,
                QuantidadeAtual = 5,
                EstoqueMinimo = 1,
                DataValidade = DateTime.Today
            });

            var venceEm7Dias = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Item Vence 7 Dias",
                Categoria = CategoriaItem.Alimento,
                QuantidadeAtual = 5,
                EstoqueMinimo = 1,
                DataValidade = DateTime.Today.AddDays(7)
            });

            var venceEm8Dias = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Item Vence 8 Dias",
                Categoria = CategoriaItem.Alimento,
                QuantidadeAtual = 5,
                EstoqueMinimo = 1,
                DataValidade = DateTime.Today.AddDays(8)
            });

            // Act
            var alertas = await _alertaService.ObterAlertasValidadeAsync(diasAlertaValidade: 30);

            // Assert
            var aHoje = alertas.Single(a => a.ItemId == venceHoje.Id);
            var a7 = alertas.Single(a => a.ItemId == venceEm7Dias.Id);
            var a8 = alertas.Single(a => a.ItemId == venceEm8Dias.Id);

            Assert.Equal(TipoAlerta.ValidadeProxima, aHoje.Tipo);
            Assert.Equal(NivelAlerta.Critico, aHoje.Nivel);
            Assert.Equal(0, aHoje.DiasParaVencer);

            Assert.Equal(NivelAlerta.Critico, a7.Nivel);
            Assert.Equal(7, a7.DiasParaVencer);

            Assert.Equal(NivelAlerta.Atencao, a8.Nivel);
            Assert.Equal(8, a8.DiasParaVencer);
        }

        [Fact]
        public async Task EdgeCase_ItemInativo_DeveBloquearMovimentacoesEIgnorarAlertas()
        {
            // Arrange: Item vencido e zerado, porém inativado
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Medicamento Descontinuado",
                Categoria = CategoriaItem.Medicamento,
                QuantidadeAtual = 0,
                EstoqueMinimo = 10,
                DataValidade = DateTime.Today.AddDays(-30)
            });

            await _itemService.AlternarStatusAtivoAsync(item.Id);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _estoqueService.RegistrarEntradaAsync(item.Id, 5, "Doador", "Tentativa em inativo"));

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _estoqueService.RegistrarSaidaAsync(item.Id, 1, "Beneficiário", "Tentativa em inativo"));

            var alertas = await _alertaService.ObterTodosAlertasAsync();
            Assert.DoesNotContain(alertas, a => a.ItemId == item.Id);
        }

        [Fact]
        public async Task EdgeCase_ExclusaoFisicaVsLogica_DevePreservarAuditoriaQuandoHaHistorico()
        {
            // Arrange
            var semHistorico = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Item Cadastrado Por Engano",
                Categoria = CategoriaItem.Outro,
                QuantidadeAtual = 0,
                EstoqueMinimo = 1
            });

            var comHistorico = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Item Com Movimentação",
                Categoria = CategoriaItem.Alimento,
                QuantidadeAtual = 10,
                EstoqueMinimo = 2
            });

            // Act
            bool excluiuSemHist = await _itemService.ExcluirItemAsync(semHistorico.Id);
            bool excluiuComHist = await _itemService.ExcluirItemAsync(comHistorico.Id);

            // Assert
            Assert.True(excluiuSemHist);
            Assert.True(excluiuComHist);

            Assert.Null(await _itemService.ObterPorIdAsync(semHistorico.Id));

            var itemPreservado = await _itemService.ObterPorIdAsync(comHistorico.Id);
            Assert.NotNull(itemPreservado);
            Assert.False(itemPreservado!.Ativo);
        }

        [Fact]
        public async Task EdgeCase_FiltroHistoricoDataFimSemHora_DeveIncluirMovimentacoesDoProprioDia()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Água Mineral 500ml",
                Categoria = CategoriaItem.Alimento,
                QuantidadeAtual = 20,
                EstoqueMinimo = 5
            });

            await _estoqueService.RegistrarSaidaAsync(item.Id, 3, "Recepção", "Consumo diário");

            // Act: DataFim passada apenas com data (TimeOfDay == 00:00:00)
            var resultado = await _estoqueService.ObterHistoricoAsync(new MovimentacaoFiltro
            {
                ItemId = item.Id,
                DataInicio = DateTime.Today,
                DataFim = DateTime.Today
            });

            // Assert
            Assert.Equal(2, resultado.Count); // Entrada inicial + saída de hoje
        }

        [Fact]
        public async Task EdgeCase_AjusteInventario_DivergenciaZeroEZeroAbsoluto_DeveRegistrarCorretamente()
        {
            // Arrange
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Kit Higiene",
                Categoria = CategoriaItem.Higiene,
                QuantidadeAtual = 15,
                EstoqueMinimo = 5
            });

            // Act 1: Conferência física bate exatamente com o sistema (diferença 0)
            var ajusteSemDivergencia = await _estoqueService.RegistrarAjusteInventarioAsync(
                item.Id, 15, "Inventário mensal sem divergência");

            // Act 2: Perda total constatada no balanço (zera estoque)
            var ajusteParaZero = await _estoqueService.RegistrarAjusteInventarioAsync(
                item.Id, 0, "Extravio constatado no balanço");

            var finalItem = await _itemService.ObterPorIdAsync(item.Id);

            // Assert
            Assert.Equal(0m, ajusteSemDivergencia.Quantidade);
            Assert.Contains("+0", ajusteSemDivergencia.Motivo);
            Assert.Equal(15m, ajusteParaZero.Quantidade);
            Assert.Contains("-15", ajusteParaZero.Motivo);
            Assert.Equal(0m, finalItem!.QuantidadeAtual);
        }

        [Fact]
        public async Task EdgeCase_ExportacaoCsvComCaracteresEspeciais_DeveEscaparDelimitadoresEQuebrasDeLinha()
        {
            // Arrange
            var relatorioService = new RelatorioService(_itemService, _estoqueService, _alertaService);
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Cesta; \"Especial\" de Natal",
                Categoria = CategoriaItem.Alimento,
                UnidadeMedida = "Caixa",
                QuantidadeAtual = 4,
                EstoqueMinimo = 1,
                Localizacao = "Galpão A;\nSetor 2"
            });

            string arquivoCsv = Path.Combine(Path.GetTempPath(), $"csv_escape_{Guid.NewGuid():N}.csv");

            try
            {
                // Act
                await relatorioService.ExportarInventarioCsvAsync(arquivoCsv);
                string[] linhas = await File.ReadAllLinesAsync(arquivoCsv);

                // Assert: Cabeçalho + 1 linha de dado (quebra de linha interna não deve gerar linha extra)
                Assert.Equal(2, linhas.Length);
                Assert.Contains("\"Cesta; \"\"Especial\"\" de Natal\"", linhas[1]);
                Assert.Contains("\"Galpão A; Setor 2\"", linhas[1]);
            }
            finally
            {
                try { File.Delete(arquivoCsv); } catch { }
            }
        }

        [Fact]
        public async Task EdgeCase_ValidacoesDeEntradaInvalida_DeveLancarExcecoesApropriadas()
        {
            var item = await _itemService.CadastrarItemAsync(new Item
            {
                Nome = "Item Válido",
                Categoria = CategoriaItem.Outro,
                QuantidadeAtual = 10,
                EstoqueMinimo = 2
            });

            await Assert.ThrowsAsync<ArgumentException>(() =>
                _itemService.CadastrarItemAsync(new Item { Nome = "   ", QuantidadeAtual = 1 }));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                _itemService.CadastrarItemAsync(new Item { Nome = "Negativo", QuantidadeAtual = -1 }));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                _estoqueService.RegistrarEntradaAsync(item.Id, 0, "Doador", "Zero"));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                _estoqueService.RegistrarSaidaAsync(item.Id, -5, "Destino", "Negativo"));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                _estoqueService.RegistrarDescarteAsync(item.Id, 1, "   "));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                _estoqueService.RegistrarAjusteInventarioAsync(item.Id, -2, "Inválido"));

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                _estoqueService.RegistrarEntradaAsync(999999, 5, "Doador", "ID inexistente"));
        }
    }
}