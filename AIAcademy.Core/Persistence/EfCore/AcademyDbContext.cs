using AIAcademy.Core.Base;
using Microsoft.EntityFrameworkCore;

namespace AIAcademy.Core.Persistence.EfCore
{
    // EF Core database context for the AI Academy world.
    public class AcademyDbContext : DbContext
    {
        public AcademyDbContext(DbContextOptions<AcademyDbContext> options) : base(options)
        {
        }

        public DbSet<RobotTeacher> Robots => Set<RobotTeacher>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new RobotTeacherConfiguration());
        }
    }
}
