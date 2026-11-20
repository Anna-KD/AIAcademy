using System.Windows;
using AIAcademy.WPF.ViewModels;

namespace AIAcademy.WPF
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}