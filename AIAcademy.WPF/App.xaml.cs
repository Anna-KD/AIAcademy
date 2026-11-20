using System.Windows;
using AIAcademy.Core.Persistence;
using AIAcademy.WPF.Services;
using AIAcademy.WPF.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AIAcademy.WPF
{
    public partial class App : Application
    {
        private ServiceProvider? _services;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();

            // Storage implementation is selected here, at application startup.
            services.AddSingleton<JsonWorldStorage>();
            services.AddSingleton<XmlWorldStorage>();
            services.AddSingleton<IWorldStorage, FileWorldStorage>();

            services.AddSingleton<IFileDialogService, FileDialogService>();
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<MainWindow>();

            _services = services.BuildServiceProvider();
            _services.GetRequiredService<MainWindow>().Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _services?.Dispose();
            base.OnExit(e);
        }
    }
}