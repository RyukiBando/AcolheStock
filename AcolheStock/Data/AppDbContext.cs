using System;
using System.Data.Common;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AcolheStock.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AcolheStock.Data
{
    public class AppDbContext : DbContext
    {
        private static readonly SqlitePragmaInterceptor PragmaInterceptor = new();
        private readonly string? _customDbPath;

        public DbSet<Item> Itens => Set<Item>();
        public DbSet<MovimentacaoEstoque> Movimentacoes => Set<MovimentacaoEstoque>();

        public AppDbContext()
        {
        }

        public AppDbContext(string dbPath)
        {
            _customDbPath = dbPath;
        }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public static string ObterCaminhoPadraoBanco()
        {
            string pastaApp = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "doa.ai"
            );

            Directory.CreateDirectory(pastaApp);
            string novoBanco = Path.Combine(pastaApp, "doa_ai.db");

            // Migra suavemente dados do banco antigo se existir
            string pastaLegada = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AcolheStock"
            );
            string bancoLegado = Path.Combine(pastaLegada, "acolhestock.db");

            if (File.Exists(bancoLegado) && !File.Exists(novoBanco))
            {
                try
                {
                    File.Copy(bancoLegado, novoBanco, true);
                }
                catch
                {
                    return bancoLegado;
                }
            }

            return novoBanco;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string caminhoBanco = _customDbPath ?? ObterCaminhoPadraoBanco();
                optionsBuilder
                    .UseSqlite($"Data Source={caminhoBanco};Default Timeout=10")
                    .AddInterceptors(PragmaInterceptor);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Item>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nome).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Descricao).HasMaxLength(500);
                entity.Property(e => e.UnidadeMedida).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Lote).HasMaxLength(50);
                entity.Property(e => e.Localizacao).HasMaxLength(100);
                entity.Property(e => e.Observacoes).HasMaxLength(500);
                entity.Property(e => e.QuantidadeAtual).HasPrecision(18, 2);
                entity.Property(e => e.EstoqueMinimo).HasPrecision(18, 2);
                entity.Property(e => e.Versao).IsConcurrencyToken();

                entity.HasIndex(e => e.Categoria);
                entity.HasIndex(e => e.DataValidade);
                entity.HasIndex(e => e.Ativo);

                entity.HasMany(e => e.Movimentacoes)
                      .WithOne(m => m.Item)
                      .HasForeignKey(m => m.ItemId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MovimentacaoEstoque>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Quantidade).HasPrecision(18, 2);
                entity.Property(e => e.OrigemDestino).HasMaxLength(150);
                entity.Property(e => e.Motivo).HasMaxLength(250);
                entity.Property(e => e.Responsavel).HasMaxLength(100);
                entity.Property(e => e.Observacao).HasMaxLength(500);

                entity.HasIndex(e => e.DataMovimentacao);
                entity.HasIndex(e => e.Tipo);
            });
        }

        private sealed class SqlitePragmaInterceptor : DbConnectionInterceptor
        {
            public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText = """
                    PRAGMA journal_mode = WAL;
                    PRAGMA synchronous = NORMAL;
                    PRAGMA foreign_keys = ON;
                    PRAGMA busy_timeout = 5000;
                    """;
                cmd.ExecuteNonQuery();
            }

            public override async Task ConnectionOpenedAsync(
                DbConnection connection,
                ConnectionEndEventData eventData,
                CancellationToken cancellationToken = default)
            {
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = """
                    PRAGMA journal_mode = WAL;
                    PRAGMA synchronous = NORMAL;
                    PRAGMA foreign_keys = ON;
                    PRAGMA busy_timeout = 5000;
                    """;
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }
    }
}