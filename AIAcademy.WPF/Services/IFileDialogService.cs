namespace AIAcademy.WPF.Services
{
    // Abstraction over file dialogs and message boxes used by the ViewModel.
    public interface IFileDialogService
    {
        string? ShowSaveDialog();   // returns null if the user cancels
        string? ShowOpenDialog();   // returns null if the user cancels
        void ShowError(string title, string message);
    }
}
