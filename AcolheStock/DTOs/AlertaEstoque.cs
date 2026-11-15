using System;
using AcolheStock.Models;

namespace AcolheStock.DTOs
{
    /// <summary>
    /// Representa um alerta automático gerado pelo sistema (Validade Vencida, Validade Próxima ou Estoque Baixo).
    /// </summary>
    public class AlertaEstoque
    {
        public int ItemId { get; set; }
        public string ItemNome { get; set; } = string.Empty;
        public CategoriaItem Categoria { get; set; }
        public TipoAlerta Tipo { get; set; }
        public NivelAlerta Nivel { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public decimal QuantidadeAtual { get; set; }
        public decimal EstoqueMinimo { get; set; }
        public string UnidadeMedida { get; set; } = string.Empty;
        public DateTime? DataValidade { get; set; }

        /// <summary>
        /// Dias restantes até o vencimento. Se negativo, indica quantos dias já passaram desde o vencimento.
        /// </summary>
        public int? DiasParaVencer { get; set; }
    }
}

