using System.Windows;
using AIAcademy.Core.Persistence;
using AIAcademy.WPF.Services;
using AIAcademy.WPF.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using AIAcademy.Core.Persistence.EfCore;
using Microsoft.EntityFrameworkCore;
namespace AIAcademy.WPF

{
    public partial class App : Application
    {
        // Connection settings for the local database (see README).
        private const string ConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=AIAcademyDb;Trusted_Connection=True;TrustServerCertificate=True;";

        // Storage implementations that can be selected at startup.
        private enum StorageKind { Files, AdoNet, EfCore }

        // Selected storage implementation.
        private static readonly StorageKind Storage = StorageKind.EfCore;
        private ServiceProvider? _services;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();

            // Storage implementation is selected here, at application startup.
            services.AddSingleton<JsonWorldStorage>();
            services.AddSingleton<XmlWorldStorage>();
            switch (Storage)
            {
                case StorageKind.AdoNet:
                    services.AddSingleton<IWorldStorage>(_ => new SqlWorldStorage(ConnectionString));
                    break;

                case StorageKind.EfCore:
                    services.AddDbContextFactory<AcademyDbContext>(options =>
                        options.UseSqlServer(AcademyDbContextFactory.DefaultConnectionString));
                    services.AddSingleton<IWorldStorage, EfWorldStorage>();
                    break;

                default:
                    services.AddSingleton<IWorldStorage, FileWorldStorage>();
                    break;
            }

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