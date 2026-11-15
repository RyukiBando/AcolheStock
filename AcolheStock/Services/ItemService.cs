using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AcolheStock.Data;
using AcolheStock.Models;
using AcolheStock.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AcolheStock.Services
{
    /// <summary>
    /// Implementação dos serviços de cadastro e manutenção de itens de doações.
    /// </summary>
    public class ItemService : IItemService
    {
        private readonly AppDbContext _context;

        public ItemService(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<Item> CadastrarItemAsync(Item item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            if (string.IsNullOrWhiteSpace(item.Nome))
                throw new ArgumentException("O nome do item é obrigatório.", nameof(item.Nome));

            if (item.QuantidadeAtual < 0)
                throw new ArgumentException("A quantidade inicial não pode ser negativa.", nameof(item.QuantidadeAtual));

            if (item.EstoqueMinimo < 0)
                throw new ArgumentException("O estoque mínimo não pode ser negativo.", nameof(item.EstoqueMinimo));

            item.Nome = item.Nome.Trim();
            item.DataCadastro = DateTime.Now;
            item.Ativo = true;

            await _context.Itens.AddAsync(item);
            await _context.SaveChangesAsync();

            // Se o item já tiver sido cadastrado com saldo inicial > 0, cria o registro histórico de entrada
            if (item.QuantidadeAtual > 0)
            {
                var entradaInicial = new MovimentacaoEstoque
                {
                    ItemId = item.Id,
                    Tipo = TipoMovimentacao.Entrada,
                    Quantidade = item.QuantidadeAtual,
                    DataMovimentacao = DateTime.Now,
                    OrigemDestino = "Saldo Inicial de Cadastro",
                    Motivo = "Inventário inicial no momento do cadastro do produto",
                    Responsavel = "Sistema"
                };

                await _context.Movimentacoes.AddAsync(entradaInicial);
                await _context.SaveChangesAsync();
            }

            return item;
        }

        public async Task<Item> AtualizarItemAsync(Item item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            if (string.IsNullOrWhiteSpace(item.Nome))
                throw new ArgumentException("O nome do item é obrigatório.", nameof(item.Nome));

            var itemExistente = await _context.Itens.FindAsync(item.Id);
            if (itemExistente == null)
                throw new KeyNotFoundException($"Item com identificador {item.Id} não foi encontrado.");

            itemExistente.Nome = item.Nome.Trim();
            itemExistente.Descricao = item.Descricao;
            itemExistente.Categoria = item.Categoria;
            itemExistente.UnidadeMedida = item.UnidadeMedida;
            itemExistente.EstoqueMinimo = item.EstoqueMinimo;
            itemExistente.DataValidade = item.DataValidade;
            itemExistente.Lote = item.Lote;
            itemExistente.Localizacao = item.Localizacao;
            itemExistente.Observacoes = item.Observacoes;
            itemExistente.DataUltimaAtualizacao = DateTime.Now;

            await _context.SaveChangesAsync();
            return itemExistente;
        }

        public async Task<Item?> ObterPorIdAsync(int id)
        {
            return await _context.Itens
                .Include(i => i.Movimentacoes)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<List<Item>> ListarItensAsync(CategoriaItem? categoria = null, bool apenasAtivos = true, string? busca = null)
        {
            var query = _context.Itens.AsQueryable();

            if (apenasAtivos)
            {
                query = query.Where(i => i.Ativo);
            }

            if (categoria.HasValue)
            {
                query = query.Where(i => i.Categoria == categoria.Value);
            }

            if (!string.IsNullOrWhiteSpace(busca))
            {
                string termo = busca.Trim().ToLower();
                query = query.Where(i =>
                    i.Nome.ToLower().Contains(termo) ||
                    (i.Descricao != null && i.Descricao.ToLower().Contains(termo)) ||
                    (i.Lote != null && i.Lote.ToLower().Contains(termo)) ||
                    (i.Localizacao != null && i.Localizacao.ToLower().Contains(termo)));
            }

            return await query.OrderBy(i => i.Nome).ToListAsync();
        }

        public async Task<bool> AlternarStatusAtivoAsync(int id)
        {
            var item = await _context.Itens.FindAsync(id);
            if (item == null)
                return false;

            item.Ativo = !item.Ativo;
            item.DataUltimaAtualizacao = DateTime.Now;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ExcluirItemAsync(int id)
        {
            var item = await _context.Itens
                .Include(i => i.Movimentacoes)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
                return false;

            // Se já existem movimentações no histórico, não exclui fisicamente para preservar a auditoria
            if (item.Movimentacoes.Any())
            {
                // Inativação lógica
                item.Ativo = false;
                item.DataUltimaAtualizacao = DateTime.Now;
                await _context.SaveChangesAsync();
                return true;
            }

            _context.Itens.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}

