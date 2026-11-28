using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AcolheStock.DTOs;
using AcolheStock.Helpers;
using AcolheStock.Models;
using AcolheStock.Services.Interfaces;
using Microsoft.Win32;

namespace AcolheStock.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IItemService _itemService;
        private readonly IEstoqueService _estoqueService;
        private readonly IAlertaService _alertaService;
        private readonly IRelatorioService _relatorioService;
        private readonly IBackupService _backupService;

        private string _currentView = "Dashboard";
        private bool _isLoading;
        private ResumoEstoque? _resumo;

        // Filtros de Itens
        private string _buscaItem = string.Empty;
        private CategoriaItem? _filtroCategoriaItem;
        private bool _apenasAtivos = true;

        // Filtros de Movimentações
        private string _buscaMovimentacao = string.Empty;
        private TipoMovimentacao? _filtroTipoMovimentacao;
        private CategoriaItem? _filtroCategoriaMovimentacao;

        // Filtros de Alertas
        private string _filtroAlertaTipo = "Todos";

        // Modal / Overlay State
        private bool _isModalOpen;
        private string _modalTipo = string.Empty;
        private string _confirmacaoTitulo = string.Empty;
        private string _confirmacaoMensagem = string.Empty;
        private Func<Task>? _acaoConfirmada;

        // Toast Notification State
        private bool _toastVisivel;
        private string _toastMensagem = string.Empty;
        private string _toastTipo = "Sucesso"; // Sucesso, Aviso, Erro
        private DispatcherTimer? _toastTimer;

        public MainViewModel(
            IItemService itemService,
            IEstoqueService estoqueService,
            IAlertaService alertaService,
            IRelatorioService relatorioService,
            IBackupService backupService)
        {
            _itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));
            _estoqueService = estoqueService ?? throw new ArgumentNullException(nameof(estoqueService));
            _alertaService = alertaService ?? throw new ArgumentNullException(nameof(alertaService));
            _relatorioService = relatorioService ?? throw new ArgumentNullException(nameof(relatorioService));
            _backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));

            ItemForm = new ItemFormViewModel();
            MovimentacaoForm = new MovimentacaoFormViewModel();

            InicializarComandos();
        }

        #region Coleções e Propriedades Observáveis

        public ItemFormViewModel ItemForm { get; }
        public MovimentacaoFormViewModel MovimentacaoForm { get; }

        public ObservableCollection<Item> Itens { get; } = new();
        public ObservableCollection<Item> TodosItensAtivos { get; } = new();
        public ObservableCollection<MovimentacaoEstoque> Movimentacoes { get; } = new();
        public ObservableCollection<AlertaEstoque> Alertas { get; } = new();
        public ObservableCollection<AlertaEstoque> AlertasUrgentesDashboard { get; } = new();
        public ObservableCollection<MovimentacaoEstoque> UltimasMovimentacoesDashboard { get; } = new();

        public string CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ResumoEstoque? Resumo
        {
            get => _resumo;
            set => SetProperty(ref _resumo, value);
        }

        public string CaminhoBancoAtual => _backupService.ObterCaminhoBancoAtual();
        public string DataHojeFormatada => DateTime.Today.ToString("dddd, dd 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("pt-BR"));

        // Filtros Itens
        public string BuscaItem
        {
            get => _buscaItem;
            set
            {
                if (SetProperty(ref _buscaItem, value))
                    _ = CarregarItensAsync();
            }
        }

        public CategoriaItem? FiltroCategoriaItem
        {
            get => _filtroCategoriaItem;
            set
            {
                if (SetProperty(ref _filtroCategoriaItem, value))
                    _ = CarregarItensAsync();
            }
        }

        public bool ApenasAtivos
        {
            get => _apenasAtivos;
            set
            {
                if (SetProperty(ref _apenasAtivos, value))
                    _ = CarregarItensAsync();
            }
        }

        // Filtros Movimentações
        public string BuscaMovimentacao
        {
            get => _buscaMovimentacao;
            set
            {
                if (SetProperty(ref _buscaMovimentacao, value))
                    _ = CarregarMovimentacoesAsync();
            }
        }

        public TipoMovimentacao? FiltroTipoMovimentacao
        {
            get => _filtroTipoMovimentacao;
            set
            {
                if (SetProperty(ref _filtroTipoMovimentacao, value))
                    _ = CarregarMovimentacoesAsync();
            }
        }

        public CategoriaItem? FiltroCategoriaMovimentacao
        {
            get => _filtroCategoriaMovimentacao;
            set
            {
                if (SetProperty(ref _filtroCategoriaMovimentacao, value))
                    _ = CarregarMovimentacoesAsync();
            }
        }

        // Filtro Alertas
        public string FiltroAlertaTipo
        {
            get => _filtroAlertaTipo;
            set
            {
                if (SetProperty(ref _filtroAlertaTipo, value))
                    _ = CarregarAlertasAsync();
            }
        }

        // Modal
        public bool IsModalOpen
        {
            get => _isModalOpen;
            set => SetProperty(ref _isModalOpen, value);
        }

        public string ModalTipo
        {
            get => _modalTipo;
            set => SetProperty(ref _modalTipo, value);
        }

        public string ConfirmacaoTitulo
        {
            get => _confirmacaoTitulo;
            set => SetProperty(ref _confirmacaoTitulo, value);
        }

        public string ConfirmacaoMensagem
        {
            get => _confirmacaoMensagem;
            set => SetProperty(ref _confirmacaoMensagem, value);
        }

        // Toast
        public bool ToastVisivel
        {
            get => _toastVisivel;
            set => SetProperty(ref _toastVisivel, value);
        }

        public string ToastMensagem
        {
            get => _toastMensagem;
            set => SetProperty(ref _toastMensagem, value);
        }

        public string ToastTipo
        {
            get => _toastTipo;
            set => SetProperty(ref _toastTipo, value);
        }

        #endregion

        #region Comandos

        public ICommand NavegarCommand { get; private set; } = null!;
        public ICommand AtualizarTudoCommand { get; private set; } = null!;

        // Itens
        public ICommand AbrirNovoItemCommand { get; private set; } = null!;
        public ICommand AbrirEditarItemCommand { get; private set; } = null!;
        public ICommand SalvarItemCommand { get; private set; } = null!;
        public ICommand AlternarStatusItemCommand { get; private set; } = null!;
        public ICommand ConfirmarExcluirItemCommand { get; private set; } = null!;

        // Movimentações
        public ICommand AbrirNovaMovimentacaoCommand { get; private set; } = null!;
        public ICommand SalvarMovimentacaoCommand { get; private set; } = null!;

        // Alertas
        public ICommand AcaoRapidaAlertaCommand { get; private set; } = null!;

        // Relatórios & Backup
        public ICommand ExportarInventarioCommand { get; private set; } = null!;
        public ICommand ExportarMovimentacoesCommand { get; private set; } = null!;
        public ICommand ExportarAlertasCommand { get; private set; } = null!;
        public ICommand CriarBackupCommand { get; private set; } = null!;
        public ICommand RestaurarBackupCommand { get; private set; } = null!;

        // Modal e Toasts
        public ICommand FecharModalCommand { get; private set; } = null!;
        public ICommand ExecutarAcaoConfirmadaCommand { get; private set; } = null!;
        public ICommand FecharToastCommand { get; private set; } = null!;

        #endregion

        private void InicializarComandos()
        {
            NavegarCommand = new RelayCommand(p =>
            {
                if (p is string viewName)
                {
                    CurrentView = viewName;
                    if (viewName == "Dashboard") _ = CarregarDashboardAsync();
                    else if (viewName == "Itens") _ = CarregarItensAsync();
                    else if (viewName == "Movimentacoes") _ = CarregarMovimentacoesAsync();
                    else if (viewName == "Alertas") _ = CarregarAlertasAsync();
                }
            });

            AtualizarTudoCommand = new AsyncRelayCommand(CarregarTudoAsync);

            // Itens
            AbrirNovoItemCommand = new RelayCommand(() =>
            {
                ItemForm.Limpar();
                ModalTipo = "ItemForm";
                IsModalOpen = true;
            });

            AbrirEditarItemCommand = new RelayCommand(param =>
            {
                if (param is Item item)
                {
                    ItemForm.CarregarDeModel(item);
                    ModalTipo = "ItemForm";
                    IsModalOpen = true;
                }
            });

            SalvarItemCommand = new AsyncRelayCommand(SalvarItemAsync);

            AlternarStatusItemCommand = new AsyncRelayCommand(async param =>
            {
                if (param is Item item)
                {
                    try
                    {
                        await _itemService.AlternarStatusAtivoAsync(item.Id);
                        ExibirToast($"Status do item '{item.Nome}' atualizado.", "Sucesso");
                        await CarregarItensAsync();
                        await CarregarDashboardAsync();
                    }
                    catch (Exception ex)
                    {
                        ExibirToast($"Erro ao alterar status: {ex.Message}", "Erro");
                    }
                }
            });

            ConfirmarExcluirItemCommand = new RelayCommand(param =>
            {
                if (param is Item item)
                {
                    ConfirmacaoTitulo = "Confirmar Exclusão de Item";
                    ConfirmacaoMensagem = $"Tem certeza que deseja excluir '{item.Nome}'?\n\nNota: Se houver histórico de movimentações, o item será desativado para preservar o histórico contábil.";
                    _acaoConfirmada = async () =>
                    {
                        try
                        {
                            await _itemService.ExcluirItemAsync(item.Id);
                            ExibirToast($"Item '{item.Nome}' excluído / desativado com sucesso.", "Sucesso");
                            await CarregarItensAsync();
                            await CarregarDashboardAsync();
                        }
                        catch (Exception ex)
                        {
                            ExibirToast($"Erro ao excluir item: {ex.Message}", "Erro");
                        }
                    };
                    ModalTipo = "Confirmacao";
                    IsModalOpen = true;
                }
            });

            // Movimentações
            AbrirNovaMovimentacaoCommand = new RelayCommand(param =>
            {
                TipoMovimentacao tipo = TipoMovimentacao.Entrada;
                Item? itemSelecionado = null;

                if (param is TipoMovimentacao t)
                {
                    tipo = t;
                }
                else if (param is string strTipo && Enum.TryParse<TipoMovimentacao>(strTipo, true, out var parsed))
                {
                    tipo = parsed;
                }
                else if (param is Item item)
                {
                    tipo = TipoMovimentacao.Entrada;
                    itemSelecionado = item;
                }
                else if (param is AlertaEstoque alerta)
                {
                    itemSelecionado = TodosItensAtivos.FirstOrDefault(i => i.Id == alerta.ItemId);
                    tipo = alerta.Tipo == TipoAlerta.ValidadeVencida ? TipoMovimentacao.Descarte : TipoMovimentacao.Entrada;
                }

                MovimentacaoForm.PrepararPara(tipo, itemSelecionado);
                ModalTipo = "MovimentacaoForm";
                IsModalOpen = true;
            });

            SalvarMovimentacaoCommand = new AsyncRelayCommand(SalvarMovimentacaoAsync);

            // Ação rápida em alerta
            AcaoRapidaAlertaCommand = new RelayCommand(param =>
            {
                if (param is AlertaEstoque alerta)
                {
                    var item = TodosItensAtivos.FirstOrDefault(i => i.Id == alerta.ItemId);
                    TipoMovimentacao tipo = alerta.Tipo == TipoAlerta.ValidadeVencida
                        ? TipoMovimentacao.Descarte
                        : TipoMovimentacao.Entrada;

                    MovimentacaoForm.PrepararPara(tipo, item);
                    ModalTipo = "MovimentacaoForm";
                    IsModalOpen = true;
                }
            });

            // Relatórios
            ExportarInventarioCommand = new AsyncRelayCommand(async () =>
            {
                var sfd = new SaveFileDialog
                {
                    Filter = "Arquivo CSV (*.csv)|*.csv",
                    FileName = $"AcolheStock_Inventario_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                    Title = "Exportar Inventário de Doações"
                };
                if (sfd.ShowDialog() == true)
                {
                    try
                    {
                        await _relatorioService.ExportarInventarioCsvAsync(sfd.FileName);
                        ExibirToast($"Inventário exportado com sucesso em:\n{Path.GetFileName(sfd.FileName)}", "Sucesso");
                    }
                    catch (Exception ex)
                    {
                        ExibirToast($"Erro ao exportar: {ex.Message}", "Erro");
                    }
                }
            });

            ExportarMovimentacoesCommand = new AsyncRelayCommand(async () =>
            {
                var sfd = new SaveFileDialog
                {
                    Filter = "Arquivo CSV (*.csv)|*.csv",
                    FileName = $"AcolheStock_Movimentacoes_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                    Title = "Exportar Histórico de Movimentações"
                };
                if (sfd.ShowDialog() == true)
                {
                    try
                    {
                        await _relatorioService.ExportarMovimentacoesCsvAsync(sfd.FileName);
                        ExibirToast($"Movimentações exportadas com sucesso em:\n{Path.GetFileName(sfd.FileName)}", "Sucesso");
                    }
                    catch (Exception ex)
                    {
                        ExibirToast($"Erro ao exportar: {ex.Message}", "Erro");
                    }
                }
            });

            ExportarAlertasCommand = new AsyncRelayCommand(async () =>
            {
                var sfd = new SaveFileDialog
                {
                    Filter = "Arquivo CSV (*.csv)|*.csv",
                    FileName = $"AcolheStock_Alertas_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                    Title = "Exportar Relatório de Alertas"
                };
                if (sfd.ShowDialog() == true)
                {
                    try
                    {
                        await _relatorioService.ExportarAlertasCsvAsync(sfd.FileName);
                        ExibirToast($"Alertas exportados com sucesso em:\n{Path.GetFileName(sfd.FileName)}", "Sucesso");
                    }
                    catch (Exception ex)
                    {
                        ExibirToast($"Erro ao exportar: {ex.Message}", "Erro");
                    }
                }
            });

            // Backup
            CriarBackupCommand = new AsyncRelayCommand(async () =>
            {
                try
                {
                    string pastaDocumentos = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    string destino = await _backupService.CriarBackupAsync(pastaDocumentos);
                    ExibirToast($"Backup criado com segurança em:\n{destino}", "Sucesso");
                }
                catch (Exception ex)
                {
                    ExibirToast($"Erro ao criar backup: {ex.Message}", "Erro");
                }
            });

            RestaurarBackupCommand = new AsyncRelayCommand(async () =>
            {
                var ofd = new OpenFileDialog
                {
                    Filter = "Backup SQLite (*.db;*.sqlite)|*.db;*.sqlite|Todos os arquivos (*.*)|*.*",
                    Title = "Selecione o arquivo de backup a restaurar"
                };
                if (ofd.ShowDialog() == true)
                {
                    ConfirmacaoTitulo = "Restaurar Banco de Dados";
                    ConfirmacaoMensagem = $"ATENÇÃO: A restauração substituirá todos os dados atuais pelo arquivo selecionado:\n{ofd.FileName}\n\nDeseja continuar?";
                    _acaoConfirmada = async () =>
                    {
                        try
                        {
                            await _backupService.RestaurarBackupAsync(ofd.FileName);
                            ExibirToast("Backup restaurado com sucesso! Dados recarregados.", "Sucesso");
                            await CarregarTudoAsync();
                        }
                        catch (Exception ex)
                        {
                            ExibirToast($"Erro ao restaurar backup: {ex.Message}", "Erro");
                        }
                    };
                    ModalTipo = "Confirmacao";
                    IsModalOpen = true;
                }
            });

            // Modal / Toast
            FecharModalCommand = new RelayCommand(() =>
            {
                IsModalOpen = false;
                _acaoConfirmada = null;
            });

            ExecutarAcaoConfirmadaCommand = new AsyncRelayCommand(async () =>
            {
                IsModalOpen = false;
                if (_acaoConfirmada != null)
                {
                    var acao = _acaoConfirmada;
                    _acaoConfirmada = null;
                    await acao();
                }
            });

            FecharToastCommand = new RelayCommand(() => ToastVisivel = false);
        }

        #region Métodos de Carregamento de Dados

        public async Task CarregarTudoAsync()
        {
            IsLoading = true;
            try
            {
                await CarregarItensBaseAsync();
                await Task.WhenAll(
                    CarregarDashboardAsync(),
                    CarregarItensAsync(),
                    CarregarMovimentacoesAsync(),
                    CarregarAlertasAsync()
                );
            }
            catch (Exception ex)
            {
                ExibirToast($"Erro ao carregar dados: {ex.Message}", "Erro");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task CarregarItensBaseAsync()
        {
            var itens = await _itemService.ListarItensAsync(apenasAtivos: true);
            TodosItensAtivos.Clear();
            foreach (var item in itens.OrderBy(i => i.Nome))
            {
                TodosItensAtivos.Add(item);
            }
        }

        public async Task CarregarDashboardAsync()
        {
            try
            {
                Resumo = await _alertaService.ObterResumoDashboardAsync(30);

                var alertas = await _alertaService.ObterTodosAlertasAsync(30);
                AlertasUrgentesDashboard.Clear();
                foreach (var alerta in alertas.Take(5))
                {
                    AlertasUrgentesDashboard.Add(alerta);
                }

                var ultimasMovs = await _estoqueService.ObterHistoricoAsync(new MovimentacaoFiltro());
                UltimasMovimentacoesDashboard.Clear();
                foreach (var m in ultimasMovs.Take(6))
                {
                    UltimasMovimentacoesDashboard.Add(m);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro no Dashboard: {ex.Message}");
            }
        }

        public async Task CarregarItensAsync()
        {
            try
            {
                var lista = await _itemService.ListarItensAsync(
                    categoria: FiltroCategoriaItem,
                    apenasAtivos: ApenasAtivos,
                    busca: string.IsNullOrWhiteSpace(BuscaItem) ? null : BuscaItem.Trim()
                );

                Itens.Clear();
                foreach (var item in lista)
                {
                    Itens.Add(item);
                }
            }
            catch (Exception ex)
            {
                ExibirToast($"Erro ao carregar itens: {ex.Message}", "Erro");
            }
        }

        public async Task CarregarMovimentacoesAsync()
        {
            try
            {
                var filtro = new MovimentacaoFiltro
                {
                    TermoBusca = string.IsNullOrWhiteSpace(BuscaMovimentacao) ? null : BuscaMovimentacao.Trim(),
                    Tipo = FiltroTipoMovimentacao,
                    Categoria = FiltroCategoriaMovimentacao
                };

                var historico = await _estoqueService.ObterHistoricoAsync(filtro);
                Movimentacoes.Clear();
                foreach (var mov in historico)
                {
                    Movimentacoes.Add(mov);
                }
            }
            catch (Exception ex)
            {
                ExibirToast($"Erro ao carregar histórico: {ex.Message}", "Erro");
            }
        }

        public async Task CarregarAlertasAsync()
        {
            try
            {
                List<AlertaEstoque> lista = FiltroAlertaTipo switch
                {
                    "Vencidos" => (await _alertaService.ObterAlertasValidadeAsync(0)).Where(a => a.Tipo == TipoAlerta.ValidadeVencida).ToList(),
                    "Proximos" => (await _alertaService.ObterAlertasValidadeAsync(30)).Where(a => a.Tipo == TipoAlerta.ValidadeProxima).ToList(),
                    "EstoqueBaixo" => await _alertaService.ObterAlertasEstoqueBaixoAsync(),
                    _ => await _alertaService.ObterTodosAlertasAsync(30)
                };

                Alertas.Clear();
                foreach (var a in lista)
                {
                    Alertas.Add(a);
                }
            }
            catch (Exception ex)
            {
                ExibirToast($"Erro ao carregar alertas: {ex.Message}", "Erro");
            }
        }

        #endregion

        #region Operações de Formulários

        private async Task SalvarItemAsync()
        {
            if (string.IsNullOrWhiteSpace(ItemForm.Nome))
            {
                ExibirToast("O nome do item é obrigatório.", "Aviso");
                return;
            }

            try
            {
                if (ItemForm.IsEditing)
                {
                    var item = await _itemService.ObterPorIdAsync(ItemForm.Id);
                    if (item == null)
                    {
                        ExibirToast("Item não encontrado no banco de dados.", "Erro");
                        return;
                    }

                    item.Nome = ItemForm.Nome;
                    item.Descricao = ItemForm.Descricao;
                    item.Categoria = ItemForm.Categoria;
                    item.UnidadeMedida = ItemForm.UnidadeMedida;
                    item.EstoqueMinimo = ItemForm.EstoqueMinimo;
                    item.DataValidade = ItemForm.DataValidade;
                    item.Lote = ItemForm.Lote;
                    item.Localizacao = ItemForm.Localizacao;
                    item.Observacoes = ItemForm.Observacoes;
                    item.Ativo = ItemForm.Ativo;

                    await _itemService.AtualizarItemAsync(item);
                    ExibirToast($"Item '{item.Nome}' atualizado com sucesso!", "Sucesso");
                }
                else
                {
                    var novoItem = new Item
                    {
                        Nome = ItemForm.Nome,
                        Descricao = ItemForm.Descricao,
                        Categoria = ItemForm.Categoria,
                        UnidadeMedida = ItemForm.UnidadeMedida,
                        QuantidadeAtual = ItemForm.QuantidadeAtual,
                        EstoqueMinimo = ItemForm.EstoqueMinimo,
                        DataValidade = ItemForm.DataValidade,
                        Lote = ItemForm.Lote,
                        Localizacao = ItemForm.Localizacao,
                        Observacoes = ItemForm.Observacoes,
                        Ativo = ItemForm.Ativo
                    };

                    await _itemService.CadastrarItemAsync(novoItem);
                    ExibirToast($"Item '{novoItem.Nome}' cadastrado com sucesso!", "Sucesso");
                }

                IsModalOpen = false;
                await CarregarItensBaseAsync();
                await CarregarItensAsync();
                await CarregarDashboardAsync();
            }
            catch (Exception ex)
            {
                ExibirToast($"Erro ao salvar item: {ex.Message}", "Erro");
            }
        }

        private async Task SalvarMovimentacaoAsync()
        {
            if (MovimentacaoForm.ItemSelecionado == null)
            {
                ExibirToast("Selecione um item para realizar a movimentação.", "Aviso");
                return;
            }

            if (MovimentacaoForm.Quantidade <= 0 && MovimentacaoForm.Tipo != TipoMovimentacao.Ajuste)
            {
                ExibirToast("A quantidade deve ser maior do que zero.", "Aviso");
                return;
            }

            try
            {
                int itemId = MovimentacaoForm.ItemSelecionado.Id;
                string? resp = string.IsNullOrWhiteSpace(MovimentacaoForm.Responsavel) ? "Voluntário" : MovimentacaoForm.Responsavel.Trim();
                string motivo = string.IsNullOrWhiteSpace(MovimentacaoForm.Motivo) ? "Movimentação manual" : MovimentacaoForm.Motivo.Trim();

                switch (MovimentacaoForm.Tipo)
                {
                    case TipoMovimentacao.Entrada:
                        await _estoqueService.RegistrarEntradaAsync(
                            itemId,
                            MovimentacaoForm.Quantidade,
                            MovimentacaoForm.OrigemDestino,
                            motivo,
                            resp,
                            MovimentacaoForm.DataValidade,
                            MovimentacaoForm.Lote,
                            MovimentacaoForm.Observacao
                        );
                        ExibirToast($"Entrada de {MovimentacaoForm.Quantidade} {MovimentacaoForm.ItemSelecionado.UnidadeMedida} registrada!", "Sucesso");
                        break;

                    case TipoMovimentacao.Saida:
                        await _estoqueService.RegistrarSaidaAsync(
                            itemId,
                            MovimentacaoForm.Quantidade,
                            MovimentacaoForm.OrigemDestino,
                            motivo,
                            resp,
                            MovimentacaoForm.Observacao
                        );
                        ExibirToast($"Saída de {MovimentacaoForm.Quantidade} {MovimentacaoForm.ItemSelecionado.UnidadeMedida} registrada!", "Sucesso");
                        break;

                    case TipoMovimentacao.Descarte:
                        await _estoqueService.RegistrarDescarteAsync(
                            itemId,
                            MovimentacaoForm.Quantidade,
                            motivo,
                            resp,
                            MovimentacaoForm.Observacao
                        );
                        ExibirToast($"Descarte de {MovimentacaoForm.Quantidade} {MovimentacaoForm.ItemSelecionado.UnidadeMedida} registrado!", "Aviso");
                        break;

                    case TipoMovimentacao.Ajuste:
                        await _estoqueService.RegistrarAjusteInventarioAsync(
                            itemId,
                            MovimentacaoForm.Quantidade,
                            motivo,
                            resp
                        );
                        ExibirToast($"Ajuste de inventário para {MovimentacaoForm.Quantidade} concluído!", "Sucesso");
                        break;
                }

                IsModalOpen = false;
                await CarregarItensBaseAsync();
                await CarregarItensAsync();
                await CarregarMovimentacoesAsync();
                await CarregarDashboardAsync();
                await CarregarAlertasAsync();
            }
            catch (Exception ex)
            {
                ExibirToast($"Erro ao registrar movimentação: {ex.Message}", "Erro");
            }
        }

        #endregion

        #region Notificação Toast

        public void ExibirToast(string mensagem, string tipo = "Sucesso")
        {
            ToastMensagem = mensagem;
            ToastTipo = tipo;
            ToastVisivel = true;

            _toastTimer?.Stop();
            _toastTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(4.5)
            };
            _toastTimer.Tick += (s, e) =>
            {
                ToastVisivel = false;
                _toastTimer.Stop();
            };
            _toastTimer.Start();
        }

        #endregion
    }
}

