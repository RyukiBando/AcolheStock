using System.Windows;
using AcolheStock.Data;

namespace AcolheStock
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Garante que o banco SQLite e tabelas existem localmente ao iniciar o app
            using var context = new AppDbContext();
            await DbInitializer.InicializarBancoAsync(context, semearDadosIniciais: true);
        }
    }
}
