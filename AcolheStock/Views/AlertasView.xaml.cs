using System.Windows;
using System.Windows.Controls;
using AcolheStock.ViewModels;

namespace AcolheStock.Views
{
    public partial class AlertasView : UserControl
    {
        public AlertasView()
        {
            InitializeComponent();
        }

        private void FiltrarVencidos_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.FiltroAlertaTipo = "Vencidos";
            }
        }

        private void FiltrarProximos_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.FiltroAlertaTipo = "Proximos";
            }
        }

        private void FiltrarEstoqueBaixo_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.FiltroAlertaTipo = "EstoqueBaixo";
            }
        }

        private void FiltrarTodos_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.FiltroAlertaTipo = "Todos";
            }
        }
    }
}

