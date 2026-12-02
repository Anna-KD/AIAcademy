using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AIAcademy.Core.Persistence.EfCore
{
    // Used only by EF tools (Add-Migration, Update-Database) to create the context.
    public class AcademyDbContextFactory : IDesignTimeDbContextFactory<AcademyDbContext>
    {
        // Separate database for the EF version, so it does not conflict with the ADO.NET tables.
        public const string DefaultConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=AIAcademyEfDb;Trusted_Connection=True;TrustServerCertificate=True;";

        public AcademyDbContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<AcademyDbContext>()
                .UseSqlServer(DefaultConnectionString)
                .Options;

            return new AcademyDbContext(options);
        }
    }
}