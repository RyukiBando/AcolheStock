using System;
using System.IO;
using System.Threading.Tasks;
using AcolheStock.Data;
using AcolheStock.Services.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AcolheStock.Services
{
    /// <summary>
    /// Gerencia cópias de segurança (backup) e restauração do banco SQLite local da ONG.
    /// </summary>
    public class BackupService : IBackupService
    {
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

            if (!Directory.Exists(pastaDestino))
            {
                Directory.CreateDirectory(pastaDestino);
            }

            if (!File.Exists(_caminhoBancoAtual))
            {
                // Se o arquivo ainda não existir no disco, garante a criação do banco antes do backup
                using var context = new AppDbContext(_caminhoBancoAtual);
                await context.Database.EnsureCreatedAsync();
            }

            string nomeArquivoBackup = $"AcolheStock_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
            string caminhoArquivoDestino = Path.Combine(pastaDestino, nomeArquivoBackup);

            // Realiza cópia segura online usando SQLite Backup API para garantir consistência
            using (var origem = new SqliteConnection($"Data Source={_caminhoBancoAtual}"))
            using (var destino = new SqliteConnection($"Data Source={caminhoArquivoDestino}"))
            {
                await origem.OpenAsync();
                await destino.OpenAsync();
                origem.BackupDatabase(destino);
            }

            return caminhoArquivoDestino;
        }

        public async Task RestaurarBackupAsync(string caminhoArquivoBackup)
        {
            if (string.IsNullOrWhiteSpace(caminhoArquivoBackup) || !File.Exists(caminhoArquivoBackup))
                throw new FileNotFoundException("Arquivo de backup não encontrado.", caminhoArquivoBackup);

            // Garante que o diretório do banco de destino existe
            string? diretorioDestino = Path.GetDirectoryName(_caminhoBancoAtual);
            if (!string.IsNullOrEmpty(diretorioDestino) && !Directory.Exists(diretorioDestino))
            {
                Directory.CreateDirectory(diretorioDestino);
            }

            // Realiza a restauração segura usando SQLite Backup API
            using (var origem = new SqliteConnection($"Data Source={caminhoArquivoBackup}"))
            using (var destino = new SqliteConnection($"Data Source={_caminhoBancoAtual}"))
            {
                await origem.OpenAsync();
                await destino.OpenAsync();
                origem.BackupDatabase(destino);
            }

            // Testa o acesso ao banco restaurado
            using var context = new AppDbContext(_caminhoBancoAtual);
            await context.Database.CanConnectAsync();
        }
    }
}

