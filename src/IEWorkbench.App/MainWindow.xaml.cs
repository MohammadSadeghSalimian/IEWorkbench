using IEWorkbench.App.ViewModels;
using System.Windows;

namespace IEWorkbench.App;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
