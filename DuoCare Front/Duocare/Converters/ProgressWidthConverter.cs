using System;
using System.Globalization;
using System.Linq;
using Microsoft.Maui.Controls;

namespace Duocare.Converters
{
    public class ProgressWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IEnumerable<Duocare.ViewModels.DashboardViewModel.NoteItem> notes)
            {
                int total = notes.Count();
                if (total == 0) return 0;

                int done = notes.Count(n => n.IsDone);
                double percent = (double)done / total;

                return 260 * percent; // ancho máximo de la barra
            }

            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
