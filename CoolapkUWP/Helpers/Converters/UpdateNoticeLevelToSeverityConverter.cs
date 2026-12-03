using CoolapkUWP.ViewModels.SettingsPages;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System;

namespace CoolapkUWP.Helpers.Converters
{
    public partial class UpdateNoticeLevelToSeverityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
            => value is UpdateNoticeLevel level
                ? level switch
                {
                    UpdateNoticeLevel.Success => InfoBarSeverity.Success,
                    UpdateNoticeLevel.Warning => InfoBarSeverity.Warning,
                    UpdateNoticeLevel.Error => InfoBarSeverity.Error,
                    _ => InfoBarSeverity.Informational,
                }
                : InfoBarSeverity.Informational;

        public object ConvertBack(object value, Type targetType, object parameter, string language)
            => throw new NotSupportedException();
    }
}
