using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AcolheStock.Data;
using AcolheStock.DTOs;
using AcolheStock.Models;
using AcolheStock.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AcolheStock.Services
{
    public class EstoqueService : IEstoqueService
    {
        private const int MaxTentativasConcorrencia = 25;
        private readonly AppDbContext _context;
        private readonly SemaphoreSlim _contextLock = new(1, 1);

        public EstoqueService(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public Task<MovimentacaoEstoque> RegistrarEntradaAsync(
            int itemId,
            decimal quantidade,
            string? origemDoador,
            string? motivo,
            string? responsavel = null,
            DateTime? dataValidade = null,
            string? lote = null,
            string? observacao = null)
        {
            if (quantidade <= 0)
                throw new ArgumentException("A quantidade de entrada deve ser maior que zero.", nameof(quantidade));

            return ExecutarMovimentacaoAtomicaAsync(itemId, item =>
            {
                if (!item.Ativo)
                    throw new InvalidOperationException($"Não é possível registrar entrada para o item '{item.Nome}' pois ele está inativo.");

                item.QuantidadeAtual += quantidade;
                item.DataUltimaAtualizacao = DateTime.Now;
                item.Versao++;

                if (dataValidade.HasValue)
                    item.DataValidade = dataValidade.Value;

                if (!string.IsNullOrWhiteSpace(lote))
                    item.Lote = lote.Trim();

                return new MovimentacaoEstoque
                {
                    ItemId = item.Id,
                    Tipo = TipoMovimentacao.Entrada,
                    Quantidade = quantidade,
                    DataMovimentacao = DateTime.Now,
                    OrigemDestino = origemDoador?.Trim(),
                    Motivo = motivo?.Trim(),
                    Responsavel = responsavel?.Trim(),
                    Observacao = observacao?.Trim()
                };
            });
        }

        public Task<MovimentacaoEstoque> RegistrarSaidaAsync(
            int itemId,
            decimal quantidade,
            string? destinoBeneficiario,
            string? motivo,
            string? responsavel = null,
            string? observacao = null)
        {
            if (quantidade <= 0)
                throw new ArgumentException("A quantidade de saída deve ser maior que zero.", nameof(quantidade));

            return ExecutarMovimentacaoAtomicaAsync(itemId, item =>
            {
                if (!item.Ativo)
                    throw new InvalidOperationException($"Não é possível registrar saída para o item '{item.Nome}' pois ele está inativo.");

                if (item.QuantidadeAtual < quantidade)
                {
                    throw new InvalidOperationException(
                        $"Saldo insuficiente para saída do item '{item.Nome}'. " +
                        $"Quantidade disponível: {item.QuantidadeAtual} {item.UnidadeMedida}, solicitada: {quantidade} {item.UnidadeMedida}.");
                }

                item.QuantidadeAtual -= quantidade;
                item.DataUltimaAtualizacao = DateTime.Now;
                item.Versao++;

                return new MovimentacaoEstoque
                {
                    ItemId = item.Id,
                    Tipo = TipoMovimentacao.Saida,
                    Quantidade = quantidade,
                    DataMovimentacao = DateTime.Now,
                    OrigemDestino = destinoBeneficiario?.Trim(),
                    Motivo = motivo?.Trim(),
                    Responsavel = responsavel?.Trim(),
                    Observacao = observacao?.Trim()
                };
            });
        }

        public Task<MovimentacaoEstoque> RegistrarDescarteAsync(
            int itemId,
            decimal quantidade,
            string motivo,
            string? responsavel = null,
            string? observacao = null)
        {
            if (quantidade <= 0)
                throw new ArgumentException("A quantidade de descarte deve ser maior que zero.", nameof(quantidade));

            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("O motivo do descarte (ex: validade vencida, produto avariado) é obrigatório.", nameof(motivo));

            return ExecutarMovimentacaoAtomicaAsync(itemId, item =>
            {
                if (item.QuantidadeAtual < quantidade)
                {
                    throw new InvalidOperationException(
                        $"Saldo insuficiente para descarte do item '{item.Nome}'. " +
                        $"Quantidade disponível: {item.QuantidadeAtual} {item.UnidadeMedida}, informada para baixa: {quantidade} {item.UnidadeMedida}.");
                }

                item.QuantidadeAtual -= quantidade;
                item.DataUltimaAtualizacao = DateTime.Now;
                item.Versao++;

                return new MovimentacaoEstoque
                {
                    ItemId = item.Id,
                    Tipo = TipoMovimentacao.Descarte,
                    Quantidade = quantidade,
                    DataMovimentacao = DateTime.Now,
                    OrigemDestino = "Baixa / Descarte",
                    Motivo = motivo.Trim(),
                    Responsavel = responsavel?.Trim(),
                    Observacao = observacao?.Trim()
                };
            });
        }

        public Task<MovimentacaoEstoque> RegistrarAjusteInventarioAsync(
            int itemId,
            decimal novaQuantidade,
            string motivo,
            string? responsavel = null)
        {
            if (novaQuantidade < 0)
                throw new ArgumentException("A nova quantidade do inventário não pode ser negativa.", nameof(novaQuantidade));

            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("A justificativa para o ajuste de inventário é obrigatória.", nameof(motivo));

            return ExecutarMovimentacaoAtomicaAsync(itemId, item =>
            {
                decimal diferenca = novaQuantidade - item.QuantidadeAtual;
                item.QuantidadeAtual = novaQuantidade;
                item.DataUltimaAtualizacao = DateTime.Now;
                item.Versao++;

                return new MovimentacaoEstoque
                {
                    ItemId = item.Id,
                    Tipo = TipoMovimentacao.Ajuste,
                    Quantidade = Math.Abs(diferenca),
                    DataMovimentacao = DateTime.Now,
                    OrigemDestino = "Ajuste de Balanço",
                    Motivo = $"{motivo.Trim()} (Diferença de {(diferenca >= 0 ? "+" : "")}{diferenca} {item.UnidadeMedida})",
                    Responsavel = responsavel?.Trim()
                };
            });
        }

        private async Task<MovimentacaoEstoque> ExecutarMovimentacaoAtomicaAsync(
            int itemId,
            Func<Item, MovimentacaoEstoque> aplicarRegra)
        {
            await _contextLock.WaitAsync();
            try
            {
                for (int tentativa = 1; tentativa <= MaxTentativasConcorrencia; tentativa++)
                {
                    await using var transaction = await _context.Database.BeginTransactionAsync();
                    MovimentacaoEstoque? movimentacao = null;

                    try
                    {
                        var item = await _context.Itens.FirstOrDefaultAsync(i => i.Id == itemId);
                        if (item == null)
                            throw new KeyNotFoundException($"Item de ID {itemId} não foi encontrado.");

                        // Garante leitura fresca do banco mesmo se o item já estava rastreado
                        await _context.Entry(item).ReloadAsync();

                        movimentacao = aplicarRegra(item);
                        await _context.Movimentacoes.AddAsync(movimentacao);
                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();

                        return movimentacao;
                    }
                    catch (DbUpdateConcurrencyException) when (tentativa < MaxTentativasConcorrencia)
                    {
                        await transaction.RollbackAsync();
                        if (movimentacao != null)
                        {
                            _context.Entry(movimentacao).State = EntityState.Detached;
                        }

                        await Task.Delay(Random.Shared.Next(1, 12));
                    }
                }

                throw new InvalidOperationException(
                    $"Não foi possível concluir a movimentação do item {itemId} devido a atualizações simultâneas. Tente novamente.");
            }
            finally
            {
                _contextLock.Release();
            }
        }

        public async Task<List<MovimentacaoEstoque>> ObterHistoricoAsync(MovimentacaoFiltro? filtro = null)
        {
            await _contextLock.WaitAsync();
            try
            {
                var query = _context.Movimentacoes
                    .AsNoTracking()
                    .Include(m => m.Item)
                    .AsQueryable();

                if (filtro != null)
                {
                    if (filtro.ItemId.HasValue)
                        query = query.Where(m => m.ItemId == filtro.ItemId.Value);

                    if (filtro.Categoria.HasValue)
                        query = query.Where(m => m.Item != null && m.Item.Categoria == filtro.Categoria.Value);

                    if (filtro.Tipo.HasValue)
                        query = query.Where(m => m.Tipo == filtro.Tipo.Value);

                    if (filtro.DataInicio.HasValue)
                        query = query.Where(m => m.DataMovimentacao >= filtro.DataInicio.Value);

                    if (filtro.DataFim.HasValue)
                    {
                        DateTime limiteFim = filtro.DataFim.Value.TimeOfDay == TimeSpan.Zero
                            ? filtro.DataFim.Value.Date.AddDays(1)
                            : filtro.DataFim.Value;

                        query = filtro.DataFim.Value.TimeOfDay == TimeSpan.Zero
                            ? query.Where(m => m.DataMovimentacao < limiteFim)
                            : query.Where(m => m.DataMovimentacao <= limiteFim);
                    }

                    if (!string.IsNullOrWhiteSpace(filtro.Responsavel))
                    {
                        string resp = filtro.Responsavel.Trim().ToLower();
                        query = query.Where(m => m.Responsavel != null && m.Responsavel.ToLower().Contains(resp));
                    }

                    if (!string.IsNullOrWhiteSpace(filtro.TermoBusca))
                    {
                        string busca = filtro.TermoBusca.Trim().ToLower();
                        query = query.Where(m =>
                            (m.OrigemDestino != null && m.OrigemDestino.ToLower().Contains(busca)) ||
                            (m.Motivo != null && m.Motivo.ToLower().Contains(busca)) ||
                            (m.Item != null && m.Item.Nome.ToLower().Contains(busca)) ||
                            (m.Observacao != null && m.Observacao.ToLower().Contains(busca)));
                    }
                }

                return await query
                    .OrderByDescending(m => m.DataMovimentacao)
                    .ToListAsync();
            }
            finally
            {
                _contextLock.Release();
            }
        }
    }
}