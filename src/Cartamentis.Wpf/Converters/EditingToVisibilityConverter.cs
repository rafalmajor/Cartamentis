using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Cartamentis.Application.ViewModels;

namespace Cartamentis.Wpf.Converters;

/// <summary>
/// Converts the editing state to visibility for TextBlock or TextBox.
/// </summary>
public class EditingToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is TopicViewModel editingTopic && parameter is string controlType)
        {
            if (controlType == "TextBlock")
            {
                return editingTopic == null ? Visibility.Visible : Visibility.Collapsed;
            }
            else if (controlType == "TextBox")
            {
                return editingTopic != null ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}