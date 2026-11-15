using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using AcolheStock.DTOs;
using AcolheStock.Models;
using AcolheStock.Services.Interfaces;

namespace AcolheStock.Services
{
    /// <summary>
    /// Implementação da exportação de relatórios em formato CSV com codificação UTF-8 com BOM
    /// e delimitador ';' para abertura direta e correta no Microsoft Excel em português.
    /// </summary>
    public class RelatorioService : IRelatorioService
    {
        private readonly IItemService _itemService;
        private readonly IEstoqueService _estoqueService;
        private readonly IAlertaService _alertaService;

        public RelatorioService(IItemService itemService, IEstoqueService estoqueService, IAlertaService alertaService)
        {
            _itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));
            _estoqueService = estoqueService ?? throw new ArgumentNullException(nameof(estoqueService));
            _alertaService = alertaService ?? throw new ArgumentNullException(nameof(alertaService));
        }

        public async Task<string> ExportarInventarioCsvAsync(string caminhoArquivoDestino, CategoriaItem? categoria = null)
        {
            var itens = await _itemService.ListarItensAsync(categoria: categoria, apenasAtivos: false);

            var sb = new StringBuilder();
            sb.AppendLine("ID;Nome;Categoria;Unidade;Quantidade Atual;Estoque Minimo;Validade;Lote;Localizacao;Status");

            foreach (var item in itens)
            {
                string validade = item.DataValidade.HasValue ? item.DataValidade.Value.ToString("dd/MM/yyyy") : "N/A";
                string status = item.Ativo ? "Ativo" : "Inativo";

                sb.AppendLine($"{item.Id};\"{Sanitizar(item.Nome)}\";{item.Categoria};\"{Sanitizar(item.UnidadeMedida)}\";{item.QuantidadeAtual};{item.EstoqueMinimo};{validade};\"{Sanitizar(item.Lote)}\";\"{Sanitizar(item.Localizacao)}\";{status}");
            }

            await GravarArquivoCsvAsync(caminhoArquivoDestino, sb.ToString());
            return caminhoArquivoDestino;
        }

        public async Task<string> ExportarMovimentacoesCsvAsync(string caminhoArquivoDestino, MovimentacaoFiltro? filtro = null)
        {
            var historico = await _estoqueService.ObterHistoricoAsync(filtro);

            var sb = new StringBuilder();
            sb.AppendLine("ID;Data;Item;Categoria;Tipo Movimentacao;Quantidade;Unidade;Origem/Destino;Motivo;Responsavel;Observacao");

            foreach (var mov in historico)
            {
                string nomeItem = mov.Item?.Nome ?? "Item Desconhecido";
                string catItem = mov.Item?.Categoria.ToString() ?? "N/A";
                string unidade = mov.Item?.UnidadeMedida ?? "";

                sb.AppendLine($"{mov.Id};{mov.DataMovimentacao:dd/MM/yyyy HH:mm};\"{Sanitizar(nomeItem)}\";{catItem};{mov.Tipo};{mov.Quantidade};\"{Sanitizar(unidade)}\";\"{Sanitizar(mov.OrigemDestino)}\";\"{Sanitizar(mov.Motivo)}\";\"{Sanitizar(mov.Responsavel)}\";\"{Sanitizar(mov.Observacao)}\"");
            }

            await GravarArquivoCsvAsync(caminhoArquivoDestino, sb.ToString());
            return caminhoArquivoDestino;
        }

        public async Task<string> ExportarAlertasCsvAsync(string caminhoArquivoDestino, int diasAlertaValidade = 30)
        {
            var alertas = await _alertaService.ObterTodosAlertasAsync(diasAlertaValidade);

            var sb = new StringBuilder();
            sb.AppendLine("Item ID;Item Nome;Categoria;Tipo Alerta;Nivel Criticidade;Dias Para Vencer;Validade;Saldo Atual;Estoque Minimo;Mensagem");

            foreach (var alerta in alertas)
            {
                string validade = alerta.DataValidade.HasValue ? alerta.DataValidade.Value.ToString("dd/MM/yyyy") : "N/A";
                string dias = alerta.DiasParaVencer.HasValue ? alerta.DiasParaVencer.Value.ToString() : "N/A";

                sb.AppendLine($"{alerta.ItemId};\"{Sanitizar(alerta.ItemNome)}\";{alerta.Categoria};{alerta.Tipo};{alerta.Nivel};{dias};{validade};{alerta.QuantidadeAtual};{alerta.EstoqueMinimo};\"{Sanitizar(alerta.Mensagem)}\"");
            }

            await GravarArquivoCsvAsync(caminhoArquivoDestino, sb.ToString());
            return caminhoArquivoDestino;
        }

        private static string Sanitizar(string? valor)
        {
            if (string.IsNullOrEmpty(valor)) return "";
            return valor.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
        }

        private static async Task GravarArquivoCsvAsync(string caminhoArquivo, string conteudo)
        {
            string? diretorio = Path.GetDirectoryName(caminhoArquivo);
            if (!string.IsNullOrEmpty(diretorio) && !Directory.Exists(diretorio))
            {
                Directory.CreateDirectory(diretorio);
            }

            // Grava com UTF-8 BOM para garantir acentuação correta no Excel brasileiro
            await File.WriteAllTextAsync(caminhoArquivo, conteudo, Encoding.UTF8);
        }
    }
}

