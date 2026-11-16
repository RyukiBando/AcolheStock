using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using AcolheStock.Data;
using AcolheStock.DTOs;
using AcolheStock.Models;
using AcolheStock.Services;
using AcolheStock.Services.Interfaces;

namespace AcolheStock
{
    public partial class MainWindow : Window
    {
        private readonly IItemService _itemService;
        private readonly IEstoqueService _estoqueService;
        private readonly IAlertaService _alertaService;
        private readonly IRelatorioService _relatorioService;
        private readonly IBackupService _backupService;

        private int? _itemEmEdicaoId = null;
        private TipoMovimentacao _tipoMovimentacaoAtual = TipoMovimentacao.Entrada;

        public MainWindow(
            IItemService itemService,
            IEstoqueService estoqueService,
            IAlertaService alertaService,
            IRelatorioService relatorioService,
            IBackupService backupService)
        {
            InitializeComponent();

            _itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));
            _estoqueService = estoqueService ?? throw new ArgumentNullException(nameof(estoqueService));
            _alertaService = alertaService ?? throw new ArgumentNullException(nameof(alertaService));
            _relatorioService = relatorioService ?? throw new ArgumentNullException(nameof(relatorioService));
            _backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));

            Loaded += MainWindow_Loaded;
        }

        public MainWindow() : this(
            App.Services?.GetService<IItemService>() ?? new ItemService(new AppDbContext()),
            App.Services?.GetService<IEstoqueService>() ?? new EstoqueService(new AppDbContext()),
            App.Services?.GetService<IAlertaService>() ?? new AlertaService(new AppDbContext()),
            App.Services?.GetService<IRelatorioService>() ?? new RelatorioService(
                App.Services?.GetService<IItemService>() ?? new ItemService(new AppDbContext()),
                App.Services?.GetService<IEstoqueService>() ?? new EstoqueService(new AppDbContext()),
                App.Services?.GetService<IAlertaService>() ?? new AlertaService(new AppDbContext())),
            App.Services?.GetService<IBackupService>() ?? new BackupService())
        {
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            txtDataAtual.Text = DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy");
            txtCaminhoBanco.Text = _backupService.ObterCaminhoBancoAtual();
            AtualizarEstiloMenuAtivo(btnNavDashboard);
            await CarregarTudoAsync();
        }

        // ==========================================
        // CARREGAMENTO DE DADOS
        // ==========================================

        private async Task CarregarTudoAsync()
        {
            try
            {
                await Task.WhenAll(
                    CarregarDashboardAsync(),
                    CarregarCatalogoAsync(),
                    CarregarMovimentacoesAsync(),
                    CarregarAlertasAsync()
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao sincronizar informações: {ex.Message}", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task CarregarDashboardAsync()
        {
            try
            {
                var resumo = await _alertaService.ObterResumoDashboardAsync();
                txtKpiTotalItens.Text = resumo.TotalItensAtivos.ToString();
                txtKpiTotalItensSub.Text = $"{resumo.TotalItensAtivos} itens ativos para distribuição";

                txtKpiEntradas.Text = resumo.TotalEntradasMesAtual.ToString("G29");
                txtKpiEntregas.Text = resumo.TotalSaidasMesAtual.ToString("G29");

                int totalAlertas = resumo.ItensVencidos + resumo.ItensComEstoqueBaixo;
                txtKpiAlertas.Text = $"{totalAlertas} pendentes";
                txtKpiAlertasSub.Text = $"{resumo.ItensVencidos} vencidos • {resumo.ItensComEstoqueBaixo} baixos";

                var alertas = await _alertaService.ObterTodosAlertasAsync();
                icAlertasDashboard.ItemsSource = alertas.Take(5).ToList();

                var historico = await _estoqueService.ObterHistoricoAsync();
                var ultimasMovs = historico.Take(6).Select(m => new MovimentacaoTabelaDto
                {
                    Id = m.Id,
                    ItemNome = m.Item?.Nome ?? "Item Desconhecido",
                    Tipo = m.Tipo,
                    Quantidade = m.Quantidade,
                    Unidade = m.Item?.UnidadeMedida ?? "UN",
                    OrigemDestino = string.IsNullOrWhiteSpace(m.OrigemDestino) ? "ONG" : m.OrigemDestino,
                    Motivo = string.IsNullOrWhiteSpace(m.Motivo) ? "Doação" : m.Motivo,
                    Responsavel = m.Responsavel ?? "",
                    Data = m.DataMovimentacao
                }).ToList();

                icMovimentacoesDashboard.ItemsSource = ultimasMovs;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao carregar dashboard: {ex.Message}");
            }
        }

        private async Task CarregarCatalogoAsync()
        {
            try
            {
                string? busca = txtBuscaCatalogo?.Text?.Trim();
                if (string.IsNullOrWhiteSpace(busca)) busca = null;

                CategoriaItem? categoria = null;
                if (cbFiltroCategoria?.SelectedItem is ComboBoxItem itemSelecionado)
                {
                    string texto = itemSelecionado.Content?.ToString() ?? "";
                    if (Enum.TryParse(texto, true, out CategoriaItem cat))
                    {
                        categoria = cat;
                    }
                }

                bool apenasAtivos = chkApenasAtivos?.IsChecked ?? true;

                var itens = await _itemService.ListarItensAsync(categoria, apenasAtivos, busca);
                var listaDto = itens.Select(i => new ItemTabelaDto
                {
                    Id = i.Id,
                    Nome = i.Nome,
                    Descricao = i.Descricao,
                    Categoria = i.Categoria,
                    UnidadeMedida = i.UnidadeMedida,
                    QuantidadeAtual = i.QuantidadeAtual,
                    EstoqueMinimo = i.EstoqueMinimo,
                    DataValidade = i.DataValidade,
                    Lote = i.Lote,
                    Localizacao = i.Localizacao,
                    Ativo = i.Ativo
                }).ToList();

                dgCatalogo.ItemsSource = listaDto;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao carregar catálogo: {ex.Message}");
            }
        }

        private async Task CarregarMovimentacoesAsync()
        {
            try
            {
                TipoMovimentacao? tipoFiltro = null;
                if (cbFiltroTipoMov?.SelectedItem is ComboBoxItem itemSelecionado)
                {
                    string texto = itemSelecionado.Content?.ToString() ?? "";
                    if (texto.Contains("Entradas")) tipoFiltro = TipoMovimentacao.Entrada;
                    else if (texto.Contains("Saídas")) tipoFiltro = TipoMovimentacao.Saida;
                    else if (texto.Contains("Descartes")) tipoFiltro = TipoMovimentacao.Descarte;
                }

                var filtro = new MovimentacaoFiltro { Tipo = tipoFiltro };
                var historico = await _estoqueService.ObterHistoricoAsync(filtro);

                var lista = historico.Select(m => new MovimentacaoTabelaDto
                {
                    Id = m.Id,
                    ItemNome = m.Item?.Nome ?? "Item Desconhecido",
                    Tipo = m.Tipo,
                    Quantidade = m.Quantidade,
                    Unidade = m.Item?.UnidadeMedida ?? "UN",
                    OrigemDestino = string.IsNullOrWhiteSpace(m.OrigemDestino) ? "-" : m.OrigemDestino,
                    Motivo = string.IsNullOrWhiteSpace(m.Motivo) ? "-" : m.Motivo,
                    Responsavel = string.IsNullOrWhiteSpace(m.Responsavel) ? "Sistema" : m.Responsavel,
                    Data = m.DataMovimentacao
                }).ToList();

                dgMovimentacoes.ItemsSource = lista;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao carregar movimentações: {ex.Message}");
            }
        }

        private async Task CarregarAlertasAsync()
        {
            try
            {
                var alertas = await _alertaService.ObterTodosAlertasAsync();
                dgAlertasCompleto.ItemsSource = alertas;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao carregar alertas: {ex.Message}");
            }
        }

        // ==========================================
        // NAVEGAÇÃO ENTRE TELAS
        // ==========================================

        private void NavDashboard_Click(object sender, RoutedEventArgs e)
        {
            EsconderTodasVisoes();
            viewDashboard.Visibility = Visibility.Visible;
            txtTituloBreadcrumb.Text = "Visão: Dashboard";
            AtualizarEstiloMenuAtivo(btnNavDashboard);
        }

        private void NavCatalogo_Click(object sender, RoutedEventArgs e)
        {
            EsconderTodasVisoes();
            viewCatalogo.Visibility = Visibility.Visible;
            txtTituloBreadcrumb.Text = "Visão: Catálogo & Doações";
            AtualizarEstiloMenuAtivo(btnNavCatalogo);
        }

        private void NavMovimentacoes_Click(object sender, RoutedEventArgs e)
        {
            EsconderTodasVisoes();
            viewMovimentacoes.Visibility = Visibility.Visible;
            txtTituloBreadcrumb.Text = "Visão: Movimentações";
            AtualizarEstiloMenuAtivo(btnNavMovimentacoes);
        }

        private void NavAlertas_Click(object sender, RoutedEventArgs e)
        {
            EsconderTodasVisoes();
            viewAlertas.Visibility = Visibility.Visible;
            txtTituloBreadcrumb.Text = "Visão: Alertas & Validades";
            AtualizarEstiloMenuAtivo(btnNavAlertas);
        }

        private void NavRelatorios_Click(object sender, RoutedEventArgs e)
        {
            EsconderTodasVisoes();
            viewRelatorios.Visibility = Visibility.Visible;
            txtTituloBreadcrumb.Text = "Visão: Relatórios & Backup";
            AtualizarEstiloMenuAtivo(btnNavRelatorios);
        }

        private void EsconderTodasVisoes()
        {
            viewDashboard.Visibility = Visibility.Collapsed;
            viewCatalogo.Visibility = Visibility.Collapsed;
            viewMovimentacoes.Visibility = Visibility.Collapsed;
            viewAlertas.Visibility = Visibility.Collapsed;
            viewRelatorios.Visibility = Visibility.Collapsed;
        }

        private void AtualizarEstiloMenuAtivo(Button botaoAtivo)
        {
            var botoes = new[] { btnNavDashboard, btnNavCatalogo, btnNavMovimentacoes, btnNavAlertas, btnNavRelatorios };
            var brushAtivo = (SolidColorBrush)FindResource("PrimaryLightBrush");
            var brushTextoAtivo = (SolidColorBrush)FindResource("PrimaryBrush");
            var brushBordaAtivo = (SolidColorBrush)FindResource("PrimaryBorderBrush");

            foreach (var b in botoes)
            {
                if (b == botaoAtivo)
                {
                    b.Background = brushAtivo;
                    b.BorderBrush = brushBordaAtivo;
                    b.Foreground = brushTextoAtivo;
                }
                else
                {
                    b.Background = Brushes.Transparent;
                    b.BorderBrush = Brushes.Transparent;
                    b.Foreground = (SolidColorBrush)FindResource("TextSecondaryBrush");
                }
            }
        }

        private async void BtnAtualizarGeral_Click(object sender, RoutedEventArgs e)
        {
            await CarregarTudoAsync();
            MessageBox.Show("Dados do estoque e painéis sincronizados com sucesso!", "doa.ai", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void FiltroCatalogo_Changed(object sender, RoutedEventArgs e)
        {
            await CarregarCatalogoAsync();
        }

        private async void FiltroMovimentacoes_Changed(object sender, RoutedEventArgs e)
        {
            await CarregarMovimentacoesAsync();
        }

        // ==========================================
        // MODAIS E AÇÕES DE PRODUTO / ITEM
        // ==========================================

        private void BtnAbrirNovoItem_Click(object sender, RoutedEventArgs e)
        {
            _itemEmEdicaoId = null;
            txtTituloModalItem.Text = "Cadastrar Novo Item no Catálogo";
            lblItemQtd.Content = "Qtd Inicial *";
            txtItemQuantidade.IsEnabled = true;

            txtItemNome.Clear();
            txtItemUnidade.Text = "UN";
            txtItemQuantidade.Text = "0";
            txtItemEstoqueMin.Text = "5";
            txtItemValidade.Clear();
            txtItemLote.Clear();
            txtItemLocalizacao.Clear();
            txtItemDescricao.Clear();
            cbItemCategoria.SelectedIndex = 0;

            AbrirModal(modalItem);
        }

        private async void BtnEditarItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int itemId)
            {
                var item = await _itemService.ObterPorIdAsync(itemId);
                if (item == null) return;

                _itemEmEdicaoId = item.Id;
                txtTituloModalItem.Text = $"Editar Item: {item.Nome}";
                lblItemQtd.Content = "Saldo Atual (Gerenciado via Movimentação)";
                txtItemQuantidade.IsEnabled = false;

                txtItemNome.Text = item.Nome;
                txtItemUnidade.Text = item.UnidadeMedida;
                txtItemQuantidade.Text = item.QuantidadeAtual.ToString("G29");
                txtItemEstoqueMin.Text = item.EstoqueMinimo.ToString("G29");
                txtItemValidade.Text = item.DataValidade.HasValue ? item.DataValidade.Value.ToString("dd/MM/yyyy") : "";
                txtItemLote.Text = item.Lote ?? "";
                txtItemLocalizacao.Text = item.Localizacao ?? "";
                txtItemDescricao.Text = item.Descricao ?? "";

                for (int i = 0; i < cbItemCategoria.Items.Count; i++)
                {
                    if (cbItemCategoria.Items[i] is ComboBoxItem cbi && cbi.Content?.ToString() == item.Categoria.ToString())
                    {
                        cbItemCategoria.SelectedIndex = i;
                        break;
                    }
                }

                AbrirModal(modalItem);
            }
        }

        private async void BtnConfirmarSalvarItem_Click(object sender, RoutedEventArgs e)
        {
            string nome = txtItemNome.Text.Trim();
            if (string.IsNullOrWhiteSpace(nome))
            {
                MessageBox.Show("Informe o nome do item.", "Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtItemNome.Focus();
                return;
            }

            string unidade = string.IsNullOrWhiteSpace(txtItemUnidade.Text) ? "UN" : txtItemUnidade.Text.Trim();

            if (!decimal.TryParse(txtItemEstoqueMin.Text.Trim(), out decimal estoqueMin) || estoqueMin < 0)
            {
                MessageBox.Show("Informe um valor válido para o estoque mínimo.", "Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime? validade = null;
            if (!string.IsNullOrWhiteSpace(txtItemValidade.Text))
            {
                if (DateTime.TryParse(txtItemValidade.Text.Trim(), out DateTime dataVal))
                {
                    validade = dataVal;
                }
                else
                {
                    MessageBox.Show("Formato de data de validade inválido. Use dia/mês/ano (Ex: 31/12/2026).", "Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            CategoriaItem categoria = CategoriaItem.Outro;
            if (cbItemCategoria.SelectedItem is ComboBoxItem cbi && Enum.TryParse(cbi.Content?.ToString(), true, out CategoriaItem cat))
            {
                categoria = cat;
            }

            try
            {
                if (_itemEmEdicaoId.HasValue)
                {
                    var item = await _itemService.ObterPorIdAsync(_itemEmEdicaoId.Value);
                    if (item != null)
                    {
                        item.Nome = nome;
                        item.Categoria = categoria;
                        item.UnidadeMedida = unidade;
                        item.EstoqueMinimo = estoqueMin;
                        item.DataValidade = validade;
                        item.Lote = txtItemLote.Text.Trim();
                        item.Localizacao = txtItemLocalizacao.Text.Trim();
                        item.Descricao = txtItemDescricao.Text.Trim();

                        await _itemService.AtualizarItemAsync(item);
                        MessageBox.Show("Item atualizado com sucesso!", "doa.ai", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    if (!decimal.TryParse(txtItemQuantidade.Text.Trim(), out decimal qtdInicial) || qtdInicial < 0)
                    {
                        MessageBox.Show("Informe uma quantidade inicial válida.", "Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var novoItem = new Item
                    {
                        Nome = nome,
                        Categoria = categoria,
                        UnidadeMedida = unidade,
                        QuantidadeAtual = qtdInicial,
                        EstoqueMinimo = estoqueMin,
                        DataValidade = validade,
                        Lote = txtItemLote.Text.Trim(),
                        Localizacao = txtItemLocalizacao.Text.Trim(),
                        Descricao = txtItemDescricao.Text.Trim()
                    };

                    await _itemService.CadastrarItemAsync(novoItem);
                    MessageBox.Show("Item cadastrado com sucesso no estoque!", "doa.ai", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                FecharModal();
                await CarregarTudoAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao salvar item: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnExcluirItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int itemId)
            {
                var item = await _itemService.ObterPorIdAsync(itemId);
                if (item == null) return;

                var confirm = MessageBox.Show(
                    $"Deseja realmente desativar/excluir o item '{item.Nome}' do catálogo?",
                    "Confirmar Exclusão",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirm == MessageBoxResult.Yes)
                {
                    try
                    {
                        await _itemService.ExcluirItemAsync(itemId);
                        MessageBox.Show("Item removido com sucesso!", "doa.ai", MessageBoxButton.OK, MessageBoxImage.Information);
                        await CarregarTudoAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Erro ao excluir item: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        // ==========================================
        // MODAIS E AÇÕES DE MOVIMENTAÇÃO (ENTRADA / SAÍDA / BAIXA)
        // ==========================================

        private async void BtnAbrirEntrada_Click(object sender, RoutedEventArgs e)
        {
            await PrepararModalMovimentacaoAsync(TipoMovimentacao.Entrada);
        }

        private async void BtnAbrirSaida_Click(object sender, RoutedEventArgs e)
        {
            await PrepararModalMovimentacaoAsync(TipoMovimentacao.Saida);
        }

        private async void BtnEntradaRapida_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int itemId)
            {
                await PrepararModalMovimentacaoAsync(TipoMovimentacao.Entrada, itemId);
            }
        }

        private async void BtnDescarteRapido_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int itemId)
            {
                await PrepararModalMovimentacaoAsync(TipoMovimentacao.Descarte, itemId);
            }
        }

        private async void BtnResolverAlerta_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int itemId)
            {
                var item = await _itemService.ObterPorIdAsync(itemId);
                if (item == null) return;

                // Se o produto está vencido, prioriza descarte; se é estoque baixo, prioriza entrada
                bool vencido = item.DataValidade.HasValue && item.DataValidade.Value.Date < DateTime.Today;
                var tipo = vencido ? TipoMovimentacao.Descarte : TipoMovimentacao.Entrada;

                await PrepararModalMovimentacaoAsync(tipo, itemId);
            }
        }

        private async Task PrepararModalMovimentacaoAsync(TipoMovimentacao tipo, int? preSelecionarItemId = null)
        {
            _tipoMovimentacaoAtual = tipo;

            var itens = await _itemService.ListarItensAsync(apenasAtivos: true);
            cbMovItem.ItemsSource = itens;

            if (preSelecionarItemId.HasValue)
            {
                cbMovItem.SelectedValue = preSelecionarItemId.Value;
            }
            else if (itens.Count > 0)
            {
                cbMovItem.SelectedIndex = 0;
            }

            txtMovQuantidade.Clear();
            txtMovObservacao.Clear();
            txtMovResponsavel.Text = "Voluntário";

            if (tipo == TipoMovimentacao.Entrada)
            {
                txtTituloModalMov.Text = "＋ Registrar Entrada de Doação";
                txtSubtituloModalMov.Text = "Adicione novos itens recebidos de doadores ou campanhas solidárias.";
                lblMovOrigemDestino.Content = "Doador / Origem *";
                txtMovOrigemDestino.Text = "Campanha Solidária";
                txtMovMotivo.Text = "Doação recebida da comunidade";
                btnConfirmarMovimentacao.Background = (SolidColorBrush)FindResource("SuccessBrush");
            }
            else if (tipo == TipoMovimentacao.Saida)
            {
                txtTituloModalMov.Text = "— Registrar Entrega / Saída para Beneficiário";
                txtSubtituloModalMov.Text = "Distribuição de itens para famílias atendidas ou setores do abrigo.";
                lblMovOrigemDestino.Content = "Família / Beneficiário / Destino *";
                txtMovOrigemDestino.Text = "Família Acolhida";
                txtMovMotivo.Text = "Entrega de cesta / kit emergencial";
                btnConfirmarMovimentacao.Background = (SolidColorBrush)FindResource("PrimaryBrush");
            }
            else
            {
                txtTituloModalMov.Text = "✓ Registrar Baixa / Descarte de Item";
                txtSubtituloModalMov.Text = "Baixa necessária por expiração de validade ou avaria no item.";
                lblMovOrigemDestino.Content = "Destino / Justificativa *";
                txtMovOrigemDestino.Text = "Descarte Regulamentar";
                txtMovMotivo.Text = "Produto fora do prazo de validade";
                btnConfirmarMovimentacao.Background = (SolidColorBrush)FindResource("DangerBrush");
            }

            AbrirModal(modalMovimentacao);
        }

        private async void BtnConfirmarMovimentacao_Click(object sender, RoutedEventArgs e)
        {
            if (cbMovItem.SelectedValue is not int itemId)
            {
                MessageBox.Show("Selecione um item.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtMovQuantidade.Text.Trim(), out decimal qtd) || qtd <= 0)
            {
                MessageBox.Show("Informe uma quantidade válida maior que zero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string origemDestino = txtMovOrigemDestino.Text.Trim();
            string motivo = txtMovMotivo.Text.Trim();
            string responsavel = txtMovResponsavel.Text.Trim();
            string obs = txtMovObservacao.Text.Trim();

            try
            {
                if (_tipoMovimentacaoAtual == TipoMovimentacao.Entrada)
                {
                    await _estoqueService.RegistrarEntradaAsync(itemId, qtd, origemDestino, motivo, responsavel, observacao: obs);
                    MessageBox.Show("Entrada de doação registrada com sucesso!", "doa.ai", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else if (_tipoMovimentacaoAtual == TipoMovimentacao.Saida)
                {
                    await _estoqueService.RegistrarSaidaAsync(itemId, qtd, origemDestino, motivo, responsavel, observacao: obs);
                    MessageBox.Show("Entrega registrada com sucesso!", "doa.ai", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    await _estoqueService.RegistrarDescarteAsync(itemId, qtd, motivo, responsavel, observacao: obs);
                    MessageBox.Show("Baixa registrada com sucesso!", "doa.ai", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                FecharModal();
                await CarregarTudoAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Falha ao registrar movimentação: {ex.Message}", "Aviso", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ==========================================
        // RELATÓRIOS E BACKUP
        // ==========================================

        private async void BtnExportarInventario_Click(object sender, RoutedEventArgs e)
        {
            var sfd = new SaveFileDialog
            {
                Title = "Salvar Relatório de Inventário",
                Filter = "Arquivo CSV (*.csv)|*.csv",
                FileName = $"Inventario_doa_ai_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    await _relatorioService.ExportarInventarioCsvAsync(sfd.FileName);
                    MessageBox.Show($"Relatório de inventário exportado com sucesso!\n\nArquivo: {sfd.FileName}", "Exportação Concluída", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao exportar CSV: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnExportarMovimentacoes_Click(object sender, RoutedEventArgs e)
        {
            var sfd = new SaveFileDialog
            {
                Title = "Salvar Histórico de Movimentações",
                Filter = "Arquivo CSV (*.csv)|*.csv",
                FileName = $"Movimentacoes_doa_ai_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    await _relatorioService.ExportarMovimentacoesCsvAsync(sfd.FileName);
                    MessageBox.Show($"Histórico contábil exportado com sucesso!\n\nArquivo: {sfd.FileName}", "Exportação Concluída", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao exportar CSV: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnExportarAlertas_Click(object sender, RoutedEventArgs e)
        {
            var sfd = new SaveFileDialog
            {
                Title = "Salvar Auditoria de Alertas e Validades",
                Filter = "Arquivo CSV (*.csv)|*.csv",
                FileName = $"Alertas_doa_ai_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    await _relatorioService.ExportarAlertasCsvAsync(sfd.FileName);
                    MessageBox.Show($"Auditoria de alertas exportada com sucesso!\n\nArquivo: {sfd.FileName}", "Exportação Concluída", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao exportar CSV: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnCriarBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string pastaDocumentos = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string caminhoBackup = await _backupService.CriarBackupAsync(pastaDocumentos);

                MessageBox.Show(
                    $"Backup seguro do banco SQLite criado com sucesso!\n\nSalvo em:\n{caminhoBackup}",
                    "Backup Concluído",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao criar backup: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnRestaurarBackup_Click(object sender, RoutedEventArgs e)
        {
            var ofd = new OpenFileDialog
            {
                Title = "Selecionar Arquivo de Backup do doa.ai",
                Filter = "Banco SQLite (*.db;*.sqlite)|*.db;*.sqlite|Todos os Arquivos (*.*)|*.*",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (ofd.ShowDialog() == true)
            {
                var confirm = MessageBox.Show(
                    "ATENÇÃO: Restaurar uma cópia de segurança substituirá os dados atuais pelo arquivo selecionado.\n\nDeseja continuar?",
                    "Restaurar Banco de Dados",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (confirm == MessageBoxResult.Yes)
                {
                    try
                    {
                        await _backupService.RestaurarBackupAsync(ofd.FileName);
                        MessageBox.Show("Banco de dados restaurado com sucesso! Os painéis serão atualizados.", "Restauração Concluída", MessageBoxButton.OK, MessageBoxImage.Information);
                        await CarregarTudoAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Erro ao restaurar backup: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        // ==========================================
        // CONTROLE DO MODAL OVERLAY
        // ==========================================

        private void AbrirModal(Border modalDesejado)
        {
            modalItem.Visibility = Visibility.Collapsed;
            modalMovimentacao.Visibility = Visibility.Collapsed;

            modalDesejado.Visibility = Visibility.Visible;
            modalOverlay.Visibility = Visibility.Visible;
        }

        private void FecharModal()
        {
            modalOverlay.Visibility = Visibility.Collapsed;
            modalItem.Visibility = Visibility.Collapsed;
            modalMovimentacao.Visibility = Visibility.Collapsed;
        }

        private void BtnFecharModal_Click(object sender, RoutedEventArgs e)
        {
            FecharModal();
        }
    }
}
