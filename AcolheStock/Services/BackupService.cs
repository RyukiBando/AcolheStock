using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AcolheStock.Data;
using AcolheStock.Services.Interfaces;
using Microsoft.Data.Sqlite;

namespace AcolheStock.Services
{
    public class BackupService : IBackupService
    {
        private static readonly SemaphoreSlim _backupLock = new(1, 1);
        private readonly string _caminhoBancoAtual;

        public BackupService(string? caminhoBanco = null)
        {
            _caminhoBancoAtual = caminhoBanco ?? AppDbContext.ObterCaminhoPadraoBanco();
        }

        public string ObterCaminhoBancoAtual() => _caminhoBancoAtual;

        public async Task<string> CriarBackupAsync(string pastaDestino)
        {
            if (string.IsNullOrWhiteSpace(pastaDestino))
                throw new ArgumentException("A pasta de destino do backup deve ser informada.", nameof(pastaDestino));

            await _backupLock.WaitAsync();
            try
            {
                Directory.CreateDirectory(pastaDestino);

                if (!File.Exists(_caminhoBancoAtual))
                {
                    using var context = new AppDbContext(_caminhoBancoAtual);
                    await DbInitializer.InicializarBancoAsync(context, semearDadosIniciais: false);
                }

                string nomeArquivoBackup = $"AcolheStock_Backup_{DateTime.Now:yyyyMMdd_HHmmss_fff}.db";
                string caminhoArquivoDestino = Path.Combine(pastaDestino, nomeArquivoBackup);

                await using (var origem = new SqliteConnection($"Data Source={_caminhoBancoAtual}"))
                await using (var destino = new SqliteConnection($"Data Source={caminhoArquivoDestino}"))
                {
                    await origem.OpenAsync();
                    await destino.OpenAsync();
                    origem.BackupDatabase(destino);
                }

                return caminhoArquivoDestino;
            }
            finally
            {
                _backupLock.Release();
            }
        }

        public async Task RestaurarBackupAsync(string caminhoArquivoBackup)
        {
            if (string.IsNullOrWhiteSpace(caminhoArquivoBackup) || !File.Exists(caminhoArquivoBackup))
                throw new FileNotFoundException("Arquivo de backup não encontrado.", caminhoArquivoBackup);

            await _backupLock.WaitAsync();
            try
            {
                string? diretorioDestino = Path.GetDirectoryName(_caminhoBancoAtual);
                if (!string.IsNullOrEmpty(diretorioDestino))
                {
                    Directory.CreateDirectory(diretorioDestino);
                }

                // Libera conexões em cache no pool antes de sobrescrever o arquivo SQLite
                SqliteConnection.ClearAllPools();

                await using (var origem = new SqliteConnection($"Data Source={caminhoArquivoBackup}"))
                await using (var destino = new SqliteConnection($"Data Source={_caminhoBancoAtual}"))
                {
                    await origem.OpenAsync();
                    await destino.OpenAsync();
                    origem.BackupDatabase(destino);
                }

                SqliteConnection.ClearAllPools();

                using var context = new AppDbContext(_caminhoBancoAtual);
                await context.Database.CanConnectAsync();
            }
            finally
            {
                _backupLock.Release();
            }
        }
    }
}