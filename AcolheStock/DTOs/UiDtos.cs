using System;
using AcolheStock.Models;

namespace AcolheStock.DTOs
{
    /// <summary>
    /// Modelo de apresentação para a tabela de itens do Catálogo.
    /// </summary>
    public class ItemTabelaDto
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public CategoriaItem Categoria { get; set; }
        public string CategoriaTexto => Categoria.ToString();
        public string UnidadeMedida { get; set; } = "UN";
        public decimal QuantidadeAtual { get; set; }
        public decimal EstoqueMinimo { get; set; }
        public DateTime? DataValidade { get; set; }
        public string? Lote { get; set; }
        public string? Localizacao { get; set; }
        public bool Ativo { get; set; }

        public string SaldoFormatado => $"{QuantidadeAtual:G29} {UnidadeMedida} (Mín: {EstoqueMinimo:G29})";
        public string ValidadeFormatada => DataValidade.HasValue ? DataValidade.Value.ToString("dd/MM/yyyy") : "-";
        public string LocalizacaoFormatada => string.IsNullOrWhiteSpace(Localizacao) ? "Geral" : Localizacao;

        public bool EstaBaixo => QuantidadeAtual <= EstoqueMinimo;
        public string StatusEstoqueTexto => QuantidadeAtual <= 0 ? "Zerado" : (EstaBaixo ? "Estoque Baixo" : "Adequado");
        public string StatusEstoqueCor => QuantidadeAtual <= 0 ? "#DC2626" : (EstaBaixo ? "#D97706" : "#16A34A");
        public string StatusEstoqueFundo => QuantidadeAtual <= 0 ? "#FEE2E2" : (EstaBaixo ? "#FEF3C7" : "#DCFCE7");

        public string CategoriaFundo => Categoria switch
        {
            CategoriaItem.Alimento => "#E0F2FE",
            CategoriaItem.Roupa => "#EDE9FE",
            CategoriaItem.Medicamento => "#E0E7FF",
            CategoriaItem.Higiene => "#CCFBF1",
            _ => "#F1F5F9"
        };

        public string CategoriaTextoCor => Categoria switch
        {
            CategoriaItem.Alimento => "#0369A1",
            CategoriaItem.Roupa => "#6D28D9",
            CategoriaItem.Medicamento => "#3730A3",
            CategoriaItem.Higiene => "#0F766E",
            _ => "#475569"
        };
    }

    /// <summary>
    /// Modelo de apresentação para linhas da lista de últimas movimentações.
    /// </summary>
    public class MovimentacaoTabelaDto
    {
        public int Id { get; set; }
        public string ItemNome { get; set; } = string.Empty;
        public TipoMovimentacao Tipo { get; set; }
        public decimal Quantidade { get; set; }
        public string Unidade { get; set; } = "UN";
        public string OrigemDestino { get; set; } = string.Empty;
        public string Motivo { get; set; } = string.Empty;
        public string Responsavel { get; set; } = string.Empty;
        public DateTime Data { get; set; }

        public string TipoTexto => Tipo.ToString();
        public string QuantidadeFormatada => $"{Quantidade:G29} {Unidade}";
        public string DataFormatada => Data.ToString("dd/MM HH:mm");
        public string SubtituloFormatado => $"{OrigemDestino} • {Motivo}";

        public string TipoFundo => Tipo switch
        {
            TipoMovimentacao.Entrada => "#DCFCE7",
            TipoMovimentacao.Saida => "#DBEAFE",
            TipoMovimentacao.Descarte => "#FEE2E2",
            _ => "#F1F5F9"
        };

        public string TipoTextoCor => Tipo switch
        {
            TipoMovimentacao.Entrada => "#166534",
            TipoMovimentacao.Saida => "#1E40AF",
            TipoMovimentacao.Descarte => "#991B1B",
            _ => "#475569"
        };
    }
}
