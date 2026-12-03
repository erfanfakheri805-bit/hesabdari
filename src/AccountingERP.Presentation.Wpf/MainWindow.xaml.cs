using System;
using System.Windows;

namespace AccountingERP.Presentation.Wpf;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        var viewModel = (MainViewModel)DataContext;
        var message = "نرم\u200Cافزار حسابداری فارسی" + Environment.NewLine +
                      "نسخهٔ " + viewModel.VersionText + Environment.NewLine + Environment.NewLine +
                      "پوشهٔ داده\u200Cها:" + Environment.NewLine + viewModel.DataFolder + Environment.NewLine + Environment.NewLine +
                      "مجوز: هنوز انتخاب نشده است (فایل LICENSE).";
        MessageBox.Show(
            this,
            message,
            "درباره\u200Cی نرم\u200Cافزار",
            MessageBoxButton.OK,
            MessageBoxImage.Information,
            MessageBoxResult.OK,
            MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
    }
}
