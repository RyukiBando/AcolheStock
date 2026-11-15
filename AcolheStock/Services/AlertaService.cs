using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AcolheStock.Data;
using AcolheStock.DTOs;
using AcolheStock.Models;
using AcolheStock.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AcolheStock.Services
{
    public class AlertaService : IAlertaService
    {
        private readonly AppDbContext _context;

        public AlertaService(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<List<AlertaEstoque>> ObterTodosAlertasAsync(int diasAlertaValidade = 30)
        {
            var itensAtivos = await _context.Itens
                .AsNoTracking()
                .Where(i => i.Ativo)
                .ToListAsync();

            var alertas = new List<AlertaEstoque>();
            alertas.AddRange(GerarAlertasValidade(itensAtivos, diasAlertaValidade));
            alertas.AddRange(GerarAlertasEstoqueBaixo(itensAtivos));

            return alertas
                .OrderByDescending(a => a.Nivel)
                .ThenBy(a => a.DiasParaVencer ?? int.MaxValue)
                .ThenBy(a => a.ItemNome)
                .ToList();
        }

        public async Task<List<AlertaEstoque>> ObterAlertasValidadeAsync(int diasAlertaValidade = 30)
        {
            var itens = await _context.Itens
                .AsNoTracking()
                .Where(i => i.Ativo && i.DataValidade.HasValue && i.QuantidadeAtual > 0)
                .ToListAsync();

            return GerarAlertasValidade(itens, diasAlertaValidade);
        }

        public async Task<List<AlertaEstoque>> ObterAlertasEstoqueBaixoAsync()
        {
            var itens = await _context.Itens
                .AsNoTracking()
                .Where(i => i.Ativo && i.QuantidadeAtual <= i.EstoqueMinimo)
                .ToListAsync();

            return GerarAlertasEstoqueBaixo(itens);
        }

        public async Task<ResumoEstoque> ObterResumoDashboardAsync(int diasAlertaValidade = 30)
        {
            DateTime hoje = DateTime.Today;
            DateTime dataLimite = hoje.AddDays(diasAlertaValidade);
            DateTime primeiroDiaMes = new(hoje.Year, hoje.Month, 1);
            DateTime primeiroDiaProximoMes = primeiroDiaMes.AddMonths(1);

            var itens = await _context.Itens.AsNoTracking().ToListAsync();

            var movimentacoesMes = await _context.Movimentacoes
                .AsNoTracking()
                .Where(m => m.DataMovimentacao >= primeiroDiaMes && m.DataMovimentacao < primeiroDiaProximoMes)
                .ToListAsync();

            return new ResumoEstoque
            {
                TotalItensCadastrados = itens.Count,
                TotalItensAtivos = itens.Count(i => i.Ativo),
                ItensComEstoqueBaixo = itens.Count(i => i.Ativo && i.QuantidadeAtual <= i.EstoqueMinimo && i.QuantidadeAtual > 0),
                ItensEstoqueZerado = itens.Count(i => i.Ativo && i.QuantidadeAtual <= 0),
                ItensVencidos = itens.Count(i =>
                    i.Ativo &&
                    i.QuantidadeAtual > 0 &&
                    i.DataValidade.HasValue &&
                    i.DataValidade.Value.Date < hoje),
                ItensProximosVencimento = itens.Count(i =>
                    i.Ativo &&
                    i.QuantidadeAtual > 0 &&
                    i.DataValidade.HasValue &&
                    i.DataValidade.Value.Date >= hoje &&
                    i.DataValidade.Value.Date <= dataLimite),
                TotalEntradasMesAtual = movimentacoesMes
                    .Where(m => m.Tipo == TipoMovimentacao.Entrada)
                    .Sum(m => m.Quantidade),
                TotalSaidasMesAtual = movimentacoesMes
                    .Where(m => m.Tipo == TipoMovimentacao.Saida)
                    .Sum(m => m.Quantidade),
                TotalDescartesMesAtual = movimentacoesMes
                    .Where(m => m.Tipo == TipoMovimentacao.Descarte)
                    .Sum(m => m.Quantidade),
                TotalMovimentacoesMesAtual = movimentacoesMes.Count
            };
        }

        private static List<AlertaEstoque> GerarAlertasValidade(IEnumerable<Item> itens, int diasAlertaValidade)
        {
            DateTime hoje = DateTime.Today;
            DateTime dataLimite = hoje.AddDays(diasAlertaValidade);
            var alertas = new List<AlertaEstoque>();

            foreach (var item in itens.Where(i => i.Ativo && i.DataValidade.HasValue && i.QuantidadeAtual > 0))
            {
                var validade = item.DataValidade!.Value.Date;
                int diferencaDias = (validade - hoje).Days;

                if (validade < hoje)
                {
                    alertas.Add(new AlertaEstoque
                    {
                        ItemId = item.Id,
                        ItemNome = item.Nome,
                        Categoria = item.Categoria,
                        Tipo = TipoAlerta.ValidadeVencida,
                        Nivel = NivelAlerta.Critico,
                        Mensagem = $"PRODUTO VENCIDO: '{item.Nome}' ({item.Categoria}) venceu há {Math.Abs(diferencaDias)} dia(s) em {validade:dd/MM/yyyy}. Saldo a descartar/avaliar: {item.QuantidadeAtual} {item.UnidadeMedida}.",
                        QuantidadeAtual = item.QuantidadeAtual,
                        EstoqueMinimo = item.EstoqueMinimo,
                        UnidadeMedida = item.UnidadeMedida,
                        DataValidade = item.DataValidade,
                        DiasParaVencer = diferencaDias
                    });
                }
                else if (validade <= dataLimite)
                {
                    var nivel = diferencaDias <= 7 ? NivelAlerta.Critico : NivelAlerta.Atencao;
                    string urgencia = diferencaDias <= 7 ? "URGENTE: Vence em breve!" : "Atenção:";

                    alertas.Add(new AlertaEstoque
                    {
                        ItemId = item.Id,
                        ItemNome = item.Nome,
                        Categoria = item.Categoria,
                        Tipo = TipoAlerta.ValidadeProxima,
                        Nivel = nivel,
                        Mensagem = $"{urgencia} '{item.Nome}' ({item.Categoria}) vence em {diferencaDias} dia(s) ({validade:dd/MM/yyyy}). Priorizar saída de {item.QuantidadeAtual} {item.UnidadeMedida}.",
                        QuantidadeAtual = item.QuantidadeAtual,
                        EstoqueMinimo = item.EstoqueMinimo,
                        UnidadeMedida = item.UnidadeMedida,
                        DataValidade = item.DataValidade,
                        DiasParaVencer = diferencaDias
                    });
                }
            }

            return alertas;
        }

        private static List<AlertaEstoque> GerarAlertasEstoqueBaixo(IEnumerable<Item> itens)
        {
            var alertas = new List<AlertaEstoque>();

            foreach (var item in itens.Where(i => i.Ativo && i.QuantidadeAtual <= i.EstoqueMinimo))
            {
                if (item.QuantidadeAtual <= 0)
                {
                    alertas.Add(new AlertaEstoque
                    {
                        ItemId = item.Id,
                        ItemNome = item.Nome,
                        Categoria = item.Categoria,
                        Tipo = TipoAlerta.EstoqueBaixo,
                        Nivel = NivelAlerta.Critico,
                        Mensagem = $"ESTOQUE ZERADO: O item '{item.Nome}' ({item.Categoria}) está completamente esgotado! Mínimo necessário: {item.EstoqueMinimo} {item.UnidadeMedida}.",
                        QuantidadeAtual = item.QuantidadeAtual,
                        EstoqueMinimo = item.EstoqueMinimo,
                        UnidadeMedida = item.UnidadeMedida,
                        DataValidade = item.DataValidade,
                        DiasParaVencer = null
                    });
                }
                else
                {
                    alertas.Add(new AlertaEstoque
                    {
                        ItemId = item.Id,
                        ItemNome = item.Nome,
                        Categoria = item.Categoria,
                        Tipo = TipoAlerta.EstoqueBaixo,
                        Nivel = NivelAlerta.Atencao,
                        Mensagem = $"ESTOQUE BAIXO: '{item.Nome}' ({item.Categoria}) possui apenas {item.QuantidadeAtual} {item.UnidadeMedida} em estoque (mínimo definido: {item.EstoqueMinimo} {item.UnidadeMedida}).",
                        QuantidadeAtual = item.QuantidadeAtual,
                        EstoqueMinimo = item.EstoqueMinimo,
                        UnidadeMedida = item.UnidadeMedida,
                        DataValidade = item.DataValidade,
                        DiasParaVencer = null
                    });
                }
            }

            return alertas;
        }
    }
}
