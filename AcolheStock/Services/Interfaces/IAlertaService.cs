using System.Collections.Generic;
using System.Threading.Tasks;
using AcolheStock.DTOs;

namespace AcolheStock.Services.Interfaces
{
    /// <summary>
    /// Interface para monitoramento e geração de alertas automáticos sobre validade e baixas no estoque.
    /// </summary>
    public interface IAlertaService
    {
        /// <summary>
        /// Retorna todos os alertas ativos (produtos vencidos, a vencer e com estoque baixo/zerado).
        /// </summary>
        /// <param name="diasAlertaValidade">Janela de dias para considerar validade próxima (padrão: 30 dias).</param>
        Task<List<AlertaEstoque>> ObterTodosAlertasAsync(int diasAlertaValidade = 30);

        /// <summary>
        /// Retorna somente alertas relacionados a datas de validade (vencidos e próximos do vencimento).
        /// </summary>
        Task<List<AlertaEstoque>> ObterAlertasValidadeAsync(int diasAlertaValidade = 30);

        /// <summary>
        /// Retorna somente alertas relacionados a níveis de estoque abaixo do mínimo ou zerados.
        /// </summary>
        Task<List<AlertaEstoque>> ObterAlertasEstoqueBaixoAsync();

        /// <summary>
        /// Gera os dados sumarizados para o painel de controle/dashboard da ONG.
        /// </summary>
        Task<ResumoEstoque> ObterResumoDashboardAsync(int diasAlertaValidade = 30);
    }
}

