using System;
using System.Collections.Generic;
using System.Linq;
using AcolheStock.Models;

namespace AcolheStock.ViewModels
{
    public class ItemFormViewModel : ViewModelBase
    {
        private int _id;
        private string _nome = string.Empty;
        private string? _descricao;
        private CategoriaItem _categoria = CategoriaItem.Alimento;
        private string _unidadeMedida = "UN";
        private decimal _quantidadeAtual;
        private decimal _estoqueMinimo = 5;
        private DateTime? _dataValidade;
        private string? _lote;
        private string? _localizacao;
        private string? _observacoes;
        private bool _ativo = true;
        private bool _isEditing;

        public int Id
        {
            get => _id;
            set => SetProperty(ref _id, value);
        }

        public string Nome
        {
            get => _nome;
            set => SetProperty(ref _nome, value);
        }

        public string? Descricao
        {
            get => _descricao;
            set => SetProperty(ref _descricao, value);
        }

        public CategoriaItem Categoria
        {
            get => _categoria;
            set => SetProperty(ref _categoria, value);
        }

        public string UnidadeMedida
        {
            get => _unidadeMedida;
            set => SetProperty(ref _unidadeMedida, value);
        }

        public decimal QuantidadeAtual
        {
            get => _quantidadeAtual;
            set => SetProperty(ref _quantidadeAtual, value);
        }

        public decimal EstoqueMinimo
        {
            get => _estoqueMinimo;
            set => SetProperty(ref _estoqueMinimo, value);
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

        public string? Localizacao
        {
            get => _localizacao;
            set => SetProperty(ref _localizacao, value);
        }

        public string? Observacoes
        {
            get => _observacoes;
            set => SetProperty(ref _observacoes, value);
        }

        public bool Ativo
        {
            get => _ativo;
            set => SetProperty(ref _ativo, value);
        }

        public bool IsEditing
        {
            get => _isEditing;
            set => SetProperty(ref _isEditing, value);
        }

        public string Titulo => IsEditing ? "Editar Item de Doação" : "Cadastrar Novo Item";

        public static IEnumerable<CategoriaItem> CategoriasDisponiveis =>
            Enum.GetValues(typeof(CategoriaItem)).Cast<CategoriaItem>();

        public static IEnumerable<string> UnidadesComuns =>
            new[] { "UN", "Pacote", "Kg", "Litro", "Caixa", "Frasco", "Peça", "Fardo", "Lata" };

        public void CarregarDeModel(Item item)
        {
            Id = item.Id;
            Nome = item.Nome;
            Descricao = item.Descricao;
            Categoria = item.Categoria;
            UnidadeMedida = item.UnidadeMedida;
            QuantidadeAtual = item.QuantidadeAtual;
            EstoqueMinimo = item.EstoqueMinimo;
            DataValidade = item.DataValidade;
            Lote = item.Lote;
            Localizacao = item.Localizacao;
            Observacoes = item.Observacoes;
            Ativo = item.Ativo;
            IsEditing = true;
        }

        public void Limpar()
        {
            Id = 0;
            Nome = string.Empty;
            Descricao = null;
            Categoria = CategoriaItem.Alimento;
            UnidadeMedida = "UN";
            QuantidadeAtual = 0;
            EstoqueMinimo = 5;
            DataValidade = null;
            Lote = null;
            Localizacao = null;
            Observacoes = null;
            Ativo = true;
            IsEditing = false;
        }
    }
}

