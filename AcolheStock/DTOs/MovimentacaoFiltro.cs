using System;
using AcolheStock.Models;

namespace AcolheStock.DTOs
{
    /// <summary>
    /// Filtros de pesquisa para consulta no histórico de movimentações.
    /// </summary>
    public class MovimentacaoFiltro
    {
        public int? ItemId { get; set; }
        public CategoriaItem? Categoria { get; set; }
        public TipoMovimentacao? Tipo { get; set; }
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        public string? TermoBusca { get; set; }
        public string? Responsavel { get; set; }
    }
}

