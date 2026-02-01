using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GpBackdoor.UI;

public static class DataGridExtensions
{
    extension(DataGrid dataGrid)
    {
        internal void GpBackdoorInit<T>(Collection<T> collection)
        {
            dataGrid.ItemsSource = collection;
            dataGrid.AutoGenerateColumns = false;
            dataGrid.IsReadOnly = true;
            dataGrid.Background = Brushes.Transparent;
            dataGrid.BorderBrush = Brushes.Transparent;
            
            dataGrid.LoadingRow += (_, e) =>
            {
                e.Row.BorderBrush = Application.Current.FindResource("BorderBrush") as SolidColorBrush;
                e.Row.BorderThickness = new Thickness(1);
            };
        }
    }
}