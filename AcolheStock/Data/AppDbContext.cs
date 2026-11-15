using System;
using System.IO;
using AcolheStock.Models;
using Microsoft.EntityFrameworkCore;

namespace AcolheStock.Data
{
    /// <summary>
    /// Contexto do Entity Framework Core configurado para SQLite local.
    /// Opera de forma totalmente offline, armazenando os dados em arquivo local.
    /// </summary>
    public class AppDbContext : DbContext
    {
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
            // Salva na pasta de dados do aplicativo local do usuário (ex: %LocalAppData%/AcolheStock/acolhestock.db)
            // garantindo permissões de leitura/escrita mesmo sem privilégios de administrador.
            string pastaApp = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AcolheStock"
            );

            if (!Directory.Exists(pastaApp))
            {
                Directory.CreateDirectory(pastaApp);
            }

            return Path.Combine(pastaApp, "acolhestock.db");
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string caminhoBanco = _customDbPath ?? ObterCaminhoPadraoBanco();
                optionsBuilder.UseSqlite($"Data Source={caminhoBanco}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuração da entidade Item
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

                // Índices para otimizar consultas comuns
                entity.HasIndex(e => e.Categoria);
                entity.HasIndex(e => e.DataValidade);
                entity.HasIndex(e => e.Ativo);

                // Relação 1 para N com Movimentações
                entity.HasMany(e => e.Movimentacoes)
                      .WithOne(m => m.Item)
                      .HasForeignKey(m => m.ItemId)
                      .OnDelete(DeleteBehavior.Restrict); // Evita exclusão acidental de itens com histórico
            });

            // Configuração da entidade MovimentacaoEstoque
            modelBuilder.Entity<MovimentacaoEstoque>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Quantidade).HasPrecision(18, 2);
                entity.Property(e => e.OrigemDestino).HasMaxLength(150);
                entity.Property(e => e.Motivo).HasMaxLength(250);
                entity.Property(e => e.Responsavel).HasMaxLength(100);
                entity.Property(e => e.Observacao).HasMaxLength(500);

                // Índices para consultas por data e tipo
                entity.HasIndex(e => e.DataMovimentacao);
                entity.HasIndex(e => e.Tipo);
            });
        }
    }
}

