namespace AcolheStock.Models
{
    /// <summary>
    /// Tipo de movimentação realizada no estoque de doações.
    /// </summary>
    public enum TipoMovimentacao
    {
        /// <summary>
        /// Entrada de doação recebida de parceiros, pessoas físicas ou empresas.
        /// </summary>
        Entrada = 1,

        /// <summary>
        /// Saída / entrega de doações a beneficiários, famílias atendidas ou setores do abrigo.
        /// </summary>
        Saida = 2,

        /// <summary>
        /// Baixa de itens por avaria, vencimento de validade ou impróprios para uso.
        /// </summary>
        Descarte = 3,

        /// <summary>
        /// Correção de contagem física/inventário.
        /// </summary>
        Ajuste = 4
    }
}

