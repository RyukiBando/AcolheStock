using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AcolheStock.Data;
using AcolheStock.Models;
using AcolheStock.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AcolheStock.Services
{
    public class ItemService : IItemService
    {
        private readonly AppDbContext _context;
        private readonly SemaphoreSlim _contextLock = new(1, 1);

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

            await _contextLock.WaitAsync();
            try
            {
                item.Nome = item.Nome.Trim();
                item.DataCadastro = DateTime.Now;
                item.Ativo = true;
                item.Versao = 1;

                await _context.Itens.AddAsync(item);

                if (item.QuantidadeAtual > 0)
                {
                    var entradaInicial = new MovimentacaoEstoque
                    {
                        Item = item,
                        Tipo = TipoMovimentacao.Entrada,
                        Quantidade = item.QuantidadeAtual,
                        DataMovimentacao = DateTime.Now,
                        OrigemDestino = "Saldo Inicial de Cadastro",
                        Motivo = "Inventário inicial no momento do cadastro do produto",
                        Responsavel = "Sistema"
                    };

                    await _context.Movimentacoes.AddAsync(entradaInicial);
                }

                await _context.SaveChangesAsync();
                return item;
            }
            finally
            {
                _contextLock.Release();
            }
        }

        public async Task<Item> AtualizarItemAsync(Item item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            if (string.IsNullOrWhiteSpace(item.Nome))
                throw new ArgumentException("O nome do item é obrigatório.", nameof(item.Nome));

            await _contextLock.WaitAsync();
            try
            {
                var itemExistente = await _context.Itens.FindAsync(item.Id);
                if (itemExistente == null)
                    throw new KeyNotFoundException($"Item com identificador {item.Id} não foi encontrado.");

                await _context.Entry(itemExistente).ReloadAsync();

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
                itemExistente.Versao++;

                await _context.SaveChangesAsync();
                return itemExistente;
            }
            finally
            {
                _contextLock.Release();
            }
        }

        public async Task<Item?> ObterPorIdAsync(int id)
        {
            await _contextLock.WaitAsync();
            try
            {
                return await _context.Itens
                    .AsNoTracking()
                    .Include(i => i.Movimentacoes)
                    .FirstOrDefaultAsync(i => i.Id == id);
            }
            finally
            {
                _contextLock.Release();
            }
        }

        public async Task<List<Item>> ListarItensAsync(CategoriaItem? categoria = null, bool apenasAtivos = true, string? busca = null)
        {
            await _contextLock.WaitAsync();
            try
            {
                var query = _context.Itens.AsNoTracking().AsQueryable();

                if (apenasAtivos)
                    query = query.Where(i => i.Ativo);

                if (categoria.HasValue)
                    query = query.Where(i => i.Categoria == categoria.Value);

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
            finally
            {
                _contextLock.Release();
            }
        }

        public async Task<bool> AlternarStatusAtivoAsync(int id)
        {
            await _contextLock.WaitAsync();
            try
            {
                var item = await _context.Itens.FindAsync(id);
                if (item == null)
                    return false;

                await _context.Entry(item).ReloadAsync();
                item.Ativo = !item.Ativo;
                item.DataUltimaAtualizacao = DateTime.Now;
                item.Versao++;

                await _context.SaveChangesAsync();
                return true;
            }
            finally
            {
                _contextLock.Release();
            }
        }

        public async Task<bool> ExcluirItemAsync(int id)
        {
            await _contextLock.WaitAsync();
            try
            {
                var item = await _context.Itens
                    .Include(i => i.Movimentacoes)
                    .FirstOrDefaultAsync(i => i.Id == id);

                if (item == null)
                    return false;

                if (item.Movimentacoes.Any())
                {
                    item.Ativo = false;
                    item.DataUltimaAtualizacao = DateTime.Now;
                    item.Versao++;
                    await _context.SaveChangesAsync();
                    return true;
                }

                try
                {
                    _context.Itens.Remove(item);
                    await _context.SaveChangesAsync();
                    return true;
                }
                catch (DbUpdateException)
                {
                    // Se uma movimentação foi inserida concorrentemente, realiza inativação lógica
                    _context.Entry(item).State = EntityState.Unchanged;
                    await _context.Entry(item).ReloadAsync();
                    item.Ativo = false;
                    item.DataUltimaAtualizacao = DateTime.Now;
                    item.Versao++;
                    await _context.SaveChangesAsync();
                    return true;
                }
            }
            finally
            {
                _contextLock.Release();
            }
        }
    }
}