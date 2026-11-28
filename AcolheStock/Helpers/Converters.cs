using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using AcolheStock.Models;
using AcolheStock.DTOs;

namespace AcolheStock.Helpers
{
    public class BoolToVisibilityConverter : IValueConverter
    {
        public bool Invert { get; set; }

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool val = value is bool b && b;
            if (Invert || (parameter is string p && p.Equals("Inverse", StringComparison.OrdinalIgnoreCase)))
            {
                val = !val;
            }
            return val ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is Visibility v && v == Visibility.Visible;
        }
    }

    public class EqualityToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null && parameter == null) return Visibility.Visible;
            if (value == null || parameter == null) return Visibility.Collapsed;

            bool matches = string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase);
            return matches ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class EqualityToBrushConverter : IValueConverter
    {
        public Brush TrueBrush { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2022C55E"));
        public Brush FalseBrush { get; set; } = Brushes.Transparent;

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null && parameter == null) return TrueBrush;
            if (value == null || parameter == null) return FalseBrush;

            bool matches = string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase);
            return matches ? TrueBrush : FalseBrush;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class EqualityToForegroundConverter : IValueConverter
    {
        public Brush TrueBrush { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#15803D"));
        public Brush FalseBrush { get; set; } = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#475569"));

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null && parameter == null) return TrueBrush;
            if (value == null || parameter == null) return FalseBrush;

            bool matches = string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase);
            return matches ? TrueBrush : FalseBrush;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class CategoriaColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is CategoriaItem cat)
            {
                bool isForeground = parameter is string p && p.Equals("Foreground", StringComparison.OrdinalIgnoreCase);
                bool isBorder = parameter is string b && b.Equals("Border", StringComparison.OrdinalIgnoreCase);

                return cat switch
                {
                    CategoriaItem.Alimento => isForeground ? new SolidColorBrush(Color.FromRgb(21, 128, 61))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#86EFAC"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DCFCE7")),

                    CategoriaItem.Medicamento => isForeground ? new SolidColorBrush(Color.FromRgb(15, 118, 110))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5EEAD4"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CCFBF1")),

                    CategoriaItem.Higiene => isForeground ? new SolidColorBrush(Color.FromRgb(3, 105, 161))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7DD3FC"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0F2FE")),

                    CategoriaItem.Roupa => isForeground ? new SolidColorBrush(Color.FromRgb(109, 40, 217))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C4B5FD"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EDE9FE")),

                    _ => isForeground ? new SolidColorBrush(Color.FromRgb(71, 85, 105))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F1F5F9"))
                };
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class TipoMovimentacaoColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is TipoMovimentacao tipo)
            {
                bool isForeground = parameter is string p && p.Equals("Foreground", StringComparison.OrdinalIgnoreCase);
                bool isBorder = parameter is string b && b.Equals("Border", StringComparison.OrdinalIgnoreCase);

                return tipo switch
                {
                    TipoMovimentacao.Entrada => isForeground ? new SolidColorBrush(Color.FromRgb(22, 163, 74))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#86EFAC"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DCFCE7")),

                    TipoMovimentacao.Saida => isForeground ? new SolidColorBrush(Color.FromRgb(2, 132, 199))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7DD3FC"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0F2FE")),

                    TipoMovimentacao.Descarte => isForeground ? new SolidColorBrush(Color.FromRgb(220, 38, 38))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCA5A5"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2")),

                    TipoMovimentacao.Ajuste => isForeground ? new SolidColorBrush(Color.FromRgb(217, 119, 6))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCD34D"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7")),

                    _ => Brushes.LightGray
                };
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class NivelAlertaColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is NivelAlerta nivel)
            {
                bool isForeground = parameter is string p && p.Equals("Foreground", StringComparison.OrdinalIgnoreCase);
                bool isBorder = parameter is string b && b.Equals("Border", StringComparison.OrdinalIgnoreCase);

                return nivel switch
                {
                    NivelAlerta.Critico => isForeground ? new SolidColorBrush(Color.FromRgb(185, 28, 28))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCA5A5"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2")),

                    NivelAlerta.Atencao => isForeground ? new SolidColorBrush(Color.FromRgb(194, 65, 12))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDBA74"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEDD5")),

                    _ => isForeground ? new SolidColorBrush(Color.FromRgb(3, 105, 161))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#BAE6FD"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F9FF"))
                };
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class TipoAlertaColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is TipoAlerta tipo)
            {
                bool isForeground = parameter is string p && p.Equals("Foreground", StringComparison.OrdinalIgnoreCase);
                bool isBorder = parameter is string b && b.Equals("Border", StringComparison.OrdinalIgnoreCase);

                return tipo switch
                {
                    TipoAlerta.ValidadeVencida => isForeground ? new SolidColorBrush(Color.FromRgb(185, 28, 28))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCA5A5"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2")),

                    TipoAlerta.ValidadeProxima => isForeground ? new SolidColorBrush(Color.FromRgb(194, 65, 12))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDBA74"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEDD5")),

                    TipoAlerta.EstoqueBaixo => isForeground ? new SolidColorBrush(Color.FromRgb(180, 83, 9))
                        : isBorder ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCD34D"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7")),

                    _ => Brushes.Transparent
                };
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class EstoqueStatusBadgeConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length >= 2 && values[0] is decimal atual && values[1] is decimal min)
            {
                bool isForeground = parameter is string p && p.Equals("Foreground", StringComparison.OrdinalIgnoreCase);
                bool isText = parameter is string t && t.Equals("Text", StringComparison.OrdinalIgnoreCase);
                bool isBorder = parameter is string b && b.Equals("Border", StringComparison.OrdinalIgnoreCase);

                if (atual <= 0)
                {
                    if (isText) return "Zerado";
                    if (isForeground) return new SolidColorBrush(Color.FromRgb(185, 28, 28));
                    if (isBorder) return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCA5A5"));
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2"));
                }
                if (atual <= min)
                {
                    if (isText) return "Estoque Baixo";
                    if (isForeground) return new SolidColorBrush(Color.FromRgb(194, 65, 12));
                    if (isBorder) return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDBA74"));
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEDD5"));
                }

                if (isText) return "Adequado";
                if (isForeground) return new SolidColorBrush(Color.FromRgb(21, 128, 61));
                if (isBorder) return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#86EFAC"));
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DCFCE7"));
            }

            return parameter is string str && str.Equals("Text", StringComparison.OrdinalIgnoreCase) ? "-" : Brushes.Transparent;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class DateFormattingConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is DateTime dt)
            {
                string format = parameter as string ?? "dd/MM/yyyy";
                return dt.ToString(format);
            }
            return "-";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
