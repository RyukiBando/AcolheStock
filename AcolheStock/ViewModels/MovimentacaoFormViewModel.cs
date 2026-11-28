using System;
using System.Collections.Generic;
using System.Linq;
using AcolheStock.Models;

namespace AcolheStock.ViewModels
{
    public class MovimentacaoFormViewModel : ViewModelBase
    {
        private TipoMovimentacao _tipo = TipoMovimentacao.Entrada;
        private Item? _itemSelecionado;
        private decimal _quantidade = 1;
        private string? _origemDestino;
        private string? _motivo;
        private string? _responsavel;
        private DateTime? _dataValidade;
        private string? _lote;
        private string? _observacao;

        public TipoMovimentacao Tipo
        {
            get => _tipo;
            set
            {
                if (SetProperty(ref _tipo, value))
                {
                    OnPropertyChanged(nameof(Titulo));
                    OnPropertyChanged(nameof(IsEntrada));
                    OnPropertyChanged(nameof(IsSaida));
                    OnPropertyChanged(nameof(IsDescarte));
                    OnPropertyChanged(nameof(IsAjuste));
                    OnPropertyChanged(nameof(RotuloOrigemDestino));
                    OnPropertyChanged(nameof(RotuloQuantidade));
                }
            }
        }

        public Item? ItemSelecionado
        {
            get => _itemSelecionado;
            set
            {
                if (SetProperty(ref _itemSelecionado, value))
                {
                    OnPropertyChanged(nameof(SaldoAtualTexto));
                    if (value != null && Tipo == TipoMovimentacao.Ajuste)
                    {
                        Quantidade = value.QuantidadeAtual;
                    }
                }
            }
        }

        public decimal Quantidade
        {
            get => _quantidade;
            set => SetProperty(ref _quantidade, value);
        }

        public string? OrigemDestino
        {
            get => _origemDestino;
            set => SetProperty(ref _origemDestino, value);
        }

        public string? Motivo
        {
            get => _motivo;
            set => SetProperty(ref _motivo, value);
        }

        public string? Responsavel
        {
            get => _responsavel;
            set => SetProperty(ref _responsavel, value);
        }

        public DateTime? DataValidade
        {
            get => _dataValidade;
            set => SetProperty(ref _dataValidade, value);
        }

        public string? Lote
        {
            get => _lote;
            set => SetProperty(ref _lote, value);
        }

        public string? Observacao
        {
            get => _observacao;
            set => SetProperty(ref _observacao, value);
        }

        public bool IsEntrada => Tipo == TipoMovimentacao.Entrada;
        public bool IsSaida => Tipo == TipoMovimentacao.Saida;
        public bool IsDescarte => Tipo == TipoMovimentacao.Descarte;
        public bool IsAjuste => Tipo == TipoMovimentacao.Ajuste;

        public string RotuloOrigemDestino => Tipo switch
        {
            TipoMovimentacao.Entrada => "Doador / Origem da Doação:",
            TipoMovimentacao.Saida => "Beneficiário / Setor Recebedor:",
            _ => "Entidade Relacionada:"
        };

        public string RotuloQuantidade => Tipo switch
        {
            TipoMovimentacao.Ajuste => "Nova Quantidade Física (Contagem Real):",
            _ => "Quantidade a Movimentar:"
        };

        public string Titulo => Tipo switch
        {
            TipoMovimentacao.Entrada => "Registrar Entrada de Doação",
            TipoMovimentacao.Saida => "Registrar Saída para Atendimento",
            TipoMovimentacao.Descarte => "Registrar Descarte / Avaria",
            TipoMovimentacao.Ajuste => "Registrar Ajuste de Inventário",
            _ => "Movimentação de Estoque"
        };

        public string SaldoAtualTexto => ItemSelecionado != null
            ? $"Saldo atual: {ItemSelecionado.QuantidadeAtual} {ItemSelecionado.UnidadeMedida}"
            : "Selecione um item";

        public void PrepararPara(TipoMovimentacao tipo, Item? itemPreSelecionado = null)
        {
            Tipo = tipo;
            ItemSelecionado = itemPreSelecionado;
            Quantidade = tipo == TipoMovimentacao.Ajuste && itemPreSelecionado != null ? itemPreSelecionado.QuantidadeAtual : 1;
            OrigemDestino = string.Empty;
            Motivo = tipo switch
            {
                TipoMovimentacao.Entrada => "Doação recebida",
                TipoMovimentacao.Saida => "Entrega a beneficiário",
                TipoMovimentacao.Descarte => "Produto vencido ou avariado",
                TipoMovimentacao.Ajuste => "Contagem física de rotina",
                _ => string.Empty
            };
            Responsavel = "Voluntário";
            DataValidade = itemPreSelecionado?.DataValidade;
            Lote = itemPreSelecionado?.Lote;
            Observacao = string.Empty;
        }
    }
}

