using System.Windows;
using AcolheStock.ViewModels;

namespace AcolheStock
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += async (s, e) => await viewModel.CarregarTudoAsync();
        }
    }
}