using System.Threading.Tasks;
using AcolheStock.DTOs;
using AcolheStock.Models;

namespace AcolheStock.Services.Interfaces
{
    /// <summary>
    /// Serviço de geração e exportação de relatórios locais (ex: CSV compatível com Excel).
    /// Essencial para prestação de contas de ONGs para doadores, parceiros e conselhos.
    /// </summary>
    public interface IRelatorioService
    {
        Task<string> ExportarInventarioCsvAsync(string caminhoArquivoDestino, CategoriaItem? categoria = null);
        Task<string> ExportarMovimentacoesCsvAsync(string caminhoArquivoDestino, MovimentacaoFiltro? filtro = null);
        Task<string> ExportarAlertasCsvAsync(string caminhoArquivoDestino, int diasAlertaValidade = 30);
    }
}

