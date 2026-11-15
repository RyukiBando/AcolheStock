using System;
using System.Windows;
using AcolheStock.Data;
using AcolheStock.Services;
using AcolheStock.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AcolheStock
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                var serviceCollection = new ServiceCollection();
                ConfigurarServicos(serviceCollection);
                Services = serviceCollection.BuildServiceProvider();

                using (var scope = Services.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    await DbInitializer.InicializarBancoAsync(context, semearDadosIniciais: true);
                }

                var mainWindow = Services.GetRequiredService<MainWindow>();
                MainWindow = mainWindow;
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Erro crítico ao inicializar o banco de dados do AcolheStock:\n\n{ex.Message}",
                    "Erro de Inicialização",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown(1);
            }
        }

        private static void ConfigurarServicos(IServiceCollection services)
        {
            services.AddScoped<AppDbContext>();
            services.AddScoped<IItemService, ItemService>();
            services.AddScoped<IEstoqueService, EstoqueService>();
            services.AddScoped<IAlertaService, AlertaService>();
            services.AddScoped<IRelatorioService, RelatorioService>();
            services.AddSingleton<IBackupService>(_ => new BackupService());

            services.AddTransient<MainWindow>();
        }
    }
}