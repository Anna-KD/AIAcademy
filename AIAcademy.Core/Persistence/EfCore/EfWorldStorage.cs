using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace AIAcademy.Core.Persistence.EfCore
{
    // Stores the world in a database using EF Core.
    // The path parameter is not used: the database is defined by the connection string.
    public class EfWorldStorage : IWorldStorage
    {
        private readonly IDbContextFactory<AcademyDbContext> _contextFactory;

        public EfWorldStorage(IDbContextFactory<AcademyDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);

            // Validate the data and create robots of the correct concrete types.
            var robots = WorldMapper.FromDto(world)
                .SelectMany(repo => repo.Robots)
                .ToList();

            await using var db = await _contextFactory.CreateDbContextAsync(token);

            // One transaction: delete the old world and insert the new one.
            // If anything fails, the transaction is not committed and the old data stays.
            await using var transaction = await db.Database.BeginTransactionAsync(token);

            await db.Robots.ExecuteDeleteAsync(token);
            db.Robots.AddRange(robots);
            await db.SaveChangesAsync(token);

            await transaction.CommitAsync(token);
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            await using var db = await _contextFactory.CreateDbContextAsync(token);

            // EF reads the "Type" column and creates MathTeacherBot, ArtTeacherBot, ...
            var robots = await db.Robots.AsNoTracking().ToListAsync(token);

            if (robots.Count == 0)
                throw new WorldDataException("The database contains no saved world.");

            // Put each robot into the repository of its type, then reuse the existing mapper.
            var world = WorldFactory.CreateEmpty();
            foreach (var robot in robots)
                world.First(repo => repo.RobotType == robot.GetType()).Add(robot);

            return WorldMapper.ToDto(world);
        }
    }
}