using System;

namespace AcolheStock.Models
{
    /// <summary>
    /// Registro de entrada, saída, descarte ou ajuste de estoque de uma doação.
    /// </summary>
    public class MovimentacaoEstoque
    {
        public int Id { get; set; }

        /// <summary>
        /// Identificador do item movimentado.
        /// </summary>
        public int ItemId { get; set; }

        /// <summary>
        /// Referência ao item movimentado.
        /// </summary>
        public virtual Item? Item { get; set; }

        /// <summary>
        /// Tipo de movimentação: Entrada, Saída, Descarte ou Ajuste.
        /// </summary>
        public TipoMovimentacao Tipo { get; set; }

        /// <summary>
        /// Quantidade movimentada (sempre valor positivo).
        /// </summary>
        public decimal Quantidade { get; set; }

        /// <summary>
        /// Data e hora exata em que a movimentação foi registrada.
        /// </summary>
        public DateTime DataMovimentacao { get; set; } = DateTime.Now;

        /// <summary>
        /// Nome do doador (em entradas) ou beneficiário/setor recebedor (em saídas).
        /// </summary>
        public string? OrigemDestino { get; set; }

        /// <summary>
        /// Motivo ou finalidade da movimentação (Ex: "Cesta básica doada à família X", "Campanha de Páscoa").
        /// </summary>
        public string? Motivo { get; set; }

        /// <summary>
        /// Nome do voluntário, colaborador ou atendente responsável pelo registro.
        /// </summary>
        public string? Responsavel { get; set; }

        /// <summary>
        /// Informações adicionais, número de recibo, termo de entrega ou observações.
        /// </summary>
        public string? Observacao { get; set; }
    }
}

