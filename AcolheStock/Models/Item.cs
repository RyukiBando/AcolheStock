using System;
using System.Collections.Generic;

namespace AcolheStock.Models
{
    public class Item
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public CategoriaItem Categoria { get; set; }
        public string UnidadeMedida { get; set; } = "UN";
        public decimal QuantidadeAtual { get; set; }
        public decimal EstoqueMinimo { get; set; }
        public DateTime? DataValidade { get; set; }
        public string? Lote { get; set; }
        public string? Localizacao { get; set; }
        public string? Observacoes { get; set; }
        public DateTime DataCadastro { get; set; } = DateTime.Now;
        public DateTime? DataUltimaAtualizacao { get; set; }
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Token de controle de concorrência otimista para evitar lost updates no saldo.
        /// </summary>
        public int Versao { get; set; } = 1;

        public virtual ICollection<MovimentacaoEstoque> Movimentacoes { get; set; } = new List<MovimentacaoEstoque>();
    }
}