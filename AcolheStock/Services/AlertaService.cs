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
    /// <summary>
    /// Serviço de inteligência e alertas automáticos sobre validade e estoque mínimo.
    /// </summary>
    public class AlertaService : IAlertaService
    {
        private readonly AppDbContext _context;

        public AlertaService(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<List<AlertaEstoque>> ObterTodosAlertasAsync(int diasAlertaValidade = 30)
        {
            var alertas = new List<AlertaEstoque>();

            var alertasValidade = await ObterAlertasValidadeAsync(diasAlertaValidade);
            var alertasEstoque = await ObterAlertasEstoqueBaixoAsync();

            alertas.AddRange(alertasValidade);
            alertas.AddRange(alertasEstoque);

            // Ordena os alertas: mais críticos primeiro, depois por nome
            return alertas
                .OrderByDescending(a => a.Nivel)
                .ThenBy(a => a.DiasParaVencer.HasValue ? a.DiasParaVencer.Value : int.MaxValue)
                .ThenBy(a => a.ItemNome)
                .ToList();
        }

        public async Task<List<AlertaEstoque>> ObterAlertasValidadeAsync(int diasAlertaValidade = 30)
        {
            DateTime hoje = DateTime.Today;
            DateTime dataLimite = hoje.AddDays(diasAlertaValidade);

            // Seleciona itens ativos que possuem data de validade definida e saldo positivo
            var itens = await _context.Itens
                .Where(i => i.Ativo && i.DataValidade.HasValue && i.QuantidadeAtual > 0)
                .ToListAsync();

            var alertas = new List<AlertaEstoque>();

            foreach (var item in itens)
            {
                var validade = item.DataValidade!.Value.Date;
                int diferencaDias = (validade - hoje).Days;

                if (validade < hoje)
                {
                    // PRODUTO VENCIDO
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
                    // VALIDADE PRÓXIMA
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

        public async Task<List<AlertaEstoque>> ObterAlertasEstoqueBaixoAsync()
        {
            var itens = await _context.Itens
                .Where(i => i.Ativo && i.QuantidadeAtual <= i.EstoqueMinimo)
                .ToListAsync();

            var alertas = new List<AlertaEstoque>();

            foreach (var item in itens)
            {
                if (item.QuantidadeAtual <= 0)
                {
                    // ESTOQUE TOTALMENTE ESGOTADO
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
                    // ESTOQUE ABAIXO DO MÍNIMO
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

        public async Task<ResumoEstoque> ObterResumoDashboardAsync(int diasAlertaValidade = 30)
        {
            DateTime hoje = DateTime.Today;
            DateTime dataLimite = hoje.AddDays(diasAlertaValidade);
            DateTime primeiroDiaMes = new DateTime(hoje.Year, hoje.Month, 1);
            DateTime primeiroDiaProximoMes = primeiroDiaMes.AddMonths(1);

            var itens = await _context.Itens.ToListAsync();

            int totalCadastrados = itens.Count;
            int totalAtivos = itens.Count(i => i.Ativo);
            int estoqueBaixo = itens.Count(i => i.Ativo && i.QuantidadeAtual <= i.EstoqueMinimo && i.QuantidadeAtual > 0);
            int estoqueZerado = itens.Count(i => i.Ativo && i.QuantidadeAtual <= 0);

            int vencidos = itens.Count(i =>
                i.Ativo &&
                i.QuantidadeAtual > 0 &&
                i.DataValidade.HasValue &&
                i.DataValidade.Value.Date < hoje);

            int proximosVencimento = itens.Count(i =>
                i.Ativo &&
                i.QuantidadeAtual > 0 &&
                i.DataValidade.HasValue &&
                i.DataValidade.Value.Date >= hoje &&
                i.DataValidade.Value.Date <= dataLimite);

            // Movimentações no mês atual
            var movimentacoesMes = await _context.Movimentacoes
                .Where(m => m.DataMovimentacao >= primeiroDiaMes && m.DataMovimentacao < primeiroDiaProximoMes)
                .ToListAsync();

            decimal totalEntradas = movimentacoesMes
                .Where(m => m.Tipo == TipoMovimentacao.Entrada)
                .Sum(m => m.Quantidade);

            decimal totalSaidas = movimentacoesMes
                .Where(m => m.Tipo == TipoMovimentacao.Saida)
                .Sum(m => m.Quantidade);

            decimal totalDescartes = movimentacoesMes
                .Where(m => m.Tipo == TipoMovimentacao.Descarte)
                .Sum(m => m.Quantidade);

            return new ResumoEstoque
            {
                TotalItensCadastrados = totalCadastrados,
                TotalItensAtivos = totalAtivos,
                ItensComEstoqueBaixo = estoqueBaixo,
                ItensEstoqueZerado = estoqueZerado,
                ItensVencidos = vencidos,
                ItensProximosVencimento = proximosVencimento,
                TotalEntradasMesAtual = totalEntradas,
                TotalSaidasMesAtual = totalSaidas,
                TotalDescartesMesAtual = totalDescartes,
                TotalMovimentacoesMesAtual = movimentacoesMes.Count
            };
        }
    }
}

