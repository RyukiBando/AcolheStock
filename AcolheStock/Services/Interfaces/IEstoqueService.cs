using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AcolheStock.DTOs;
using AcolheStock.Models;

namespace AcolheStock.Services.Interfaces
{
    /// <summary>
    /// Interface para movimentações de estoque (entradas de doações, saídas para beneficiários, baixas e inventário).
    /// </summary>
    public interface IEstoqueService
    {
        Task<MovimentacaoEstoque> RegistrarEntradaAsync(
            int itemId,
            decimal quantidade,
            string? origemDoador,
            string? motivo,
            string? responsavel = null,
            DateTime? dataValidade = null,
            string? lote = null,
            string? observacao = null);

        Task<MovimentacaoEstoque> RegistrarSaidaAsync(
            int itemId,
            decimal quantidade,
            string? destinoBeneficiario,
            string? motivo,
            string? responsavel = null,
            string? observacao = null);

        Task<MovimentacaoEstoque> RegistrarDescarteAsync(
            int itemId,
            decimal quantidade,
            string motivo,
            string? responsavel = null,
            string? observacao = null);

        Task<MovimentacaoEstoque> RegistrarAjusteInventarioAsync(
            int itemId,
            decimal novaQuantidade,
            string motivo,
            string? responsavel = null);

        Task<List<MovimentacaoEstoque>> ObterHistoricoAsync(MovimentacaoFiltro? filtro = null);
    }
}

