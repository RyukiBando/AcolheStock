using System;
using System.Collections.Generic;

namespace AcolheStock.Models
{
    /// <summary>
    /// Representa um item ou produto em estoque (alimento, roupa, medicamento, etc.).
    /// </summary>
    public class Item
    {
        public int Id { get; set; }

        /// <summary>
        /// Nome descritivo do item (Ex: Arroz Branco 5kg, Paracetamol 500mg, Cobertor Solteiro).
        /// </summary>
        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// Detalhes ou descrição adicional sobre o item.
        /// </summary>
        public string? Descricao { get; set; }

        /// <summary>
        /// Categoria da doação (Alimento, Roupa, Medicamento, Higiene, Outro).
        /// </summary>
        public CategoriaItem Categoria { get; set; }

        /// <summary>
        /// Unidade de medida (Ex: UN, KG, LITRO, CAIXA, PACOTE, PEÇA).
        /// </summary>
        public string UnidadeMedida { get; set; } = "UN";

        /// <summary>
        /// Saldo físico atual em estoque.
        /// </summary>
        public decimal QuantidadeAtual { get; set; }

        /// <summary>
        /// Quantidade mínima desejável. Quando a QuantidadeAtual for menor ou igual a esse valor,
        /// o sistema gerará um alerta automático de estoque baixo.
        /// </summary>
        public decimal EstoqueMinimo { get; set; }

        /// <summary>
        /// Data de validade do produto (crucial para alimentos e medicamentos perecíveis).
        /// </summary>
        public DateTime? DataValidade { get; set; }

        /// <summary>
        /// Lote de fabricação/controle (muito relevante para medicamentos e alimentos).
        /// </summary>
        public string? Lote { get; set; }

        /// <summary>
        /// Local físico de armazenamento (Ex: "Armário A - Prateleira 2", "Despensa Geral", "Freezer").
        /// </summary>
        public string? Localizacao { get; set; }

        /// <summary>
        /// Notas adicionais ou restrições (Ex: "Guardar refrigerado", "Tamanho G", etc.).
        /// </summary>
        public string? Observacoes { get; set; }

        /// <summary>
        /// Data de cadastro inicial do item no sistema.
        /// </summary>
        public DateTime DataCadastro { get; set; } = DateTime.Now;

        /// <summary>
        /// Data do último ajuste ou movimentação do item.
        /// </summary>
        public DateTime? DataUltimaAtualizacao { get; set; }

        /// <summary>
        /// Indica se o item está ativo para movimentações no estoque.
        /// </summary>
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Histórico de movimentações associadas a este item.
        /// </summary>
        public virtual ICollection<MovimentacaoEstoque> Movimentacoes { get; set; } = new List<MovimentacaoEstoque>();
    }
}

