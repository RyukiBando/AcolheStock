using System.Collections.Generic;
using System.Threading.Tasks;
using AcolheStock.Models;

namespace AcolheStock.Services.Interfaces
{
    /// <summary>
    /// Interface para gerenciamento e cadastro de itens de doações.
    /// </summary>
    public interface IItemService
    {
        Task<Item> CadastrarItemAsync(Item item);
        Task<Item> AtualizarItemAsync(Item item);
        Task<Item?> ObterPorIdAsync(int id);
        Task<List<Item>> ListarItensAsync(CategoriaItem? categoria = null, bool apenasAtivos = true, string? busca = null);
        Task<bool> AlternarStatusAtivoAsync(int id);
        Task<bool> ExcluirItemAsync(int id);
    }
}

