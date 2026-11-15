namespace AcolheStock.DTOs
{
    /// <summary>
    /// Resumo estatístico do estoque para painel/dashboard da ONG ou abrigo.
    /// </summary>
    public class ResumoEstoque
    {
        public int TotalItensCadastrados { get; set; }
        public int TotalItensAtivos { get; set; }
        public int ItensComEstoqueBaixo { get; set; }
        public int ItensEstoqueZerado { get; set; }
        public int ItensVencidos { get; set; }
        public int ItensProximosVencimento { get; set; }

        public decimal TotalEntradasMesAtual { get; set; }
        public decimal TotalSaidasMesAtual { get; set; }
        public decimal TotalDescartesMesAtual { get; set; }

        public int TotalMovimentacoesMesAtual { get; set; }
    }
}

