using System.Windows;
using AcolheStock.Data;

namespace AcolheStock
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            TxtStatusBanco.Text = $"Banco SQLite ativo em:\n{AppDbContext.ObterCaminhoPadraoBanco()}";
        }
    }
}