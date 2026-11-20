using System.Windows;
using Microsoft.Win32;

namespace AIAcademy.WPF.Services
{
    public class FileDialogService : IFileDialogService
    {
        public string? ShowSaveDialog()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JSON (*.json)|*.json|XML (*.xml)|*.xml",
                FileName = "world",
                AddExtension = true
            };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public string? ShowOpenDialog()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "World files (*.json;*.xml)|*.json;*.xml|All files (*.*)|*.*"
            };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public void ShowError(string title, string message) =>
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}