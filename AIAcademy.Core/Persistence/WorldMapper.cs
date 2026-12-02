using System;
using System.Collections.Generic;
using System.Linq;
using AIAcademy.Core.Base;
using AIAcademy.Core.Repositories;

namespace AIAcademy.Core.Persistence
{
    public static class WorldMapper
    {
        public const int CurrentVersion = 1;

        // ===== Мир -> DTO (для сохранения) =====
        public static WorldDto ToDto(IEnumerable<IRepositoryEntry> repositories) => new()
        {
            Version = CurrentVersion,
            SavedAtUtc = DateTime.UtcNow,
            Robots = repositories
                .SelectMany(repo => repo.Robots.Select(r => new RobotDto
                {
                    Id = r.Id,
                    Type = repo.Name,          // "Math", "Art"...
                    Name = r.Name,
                    BatteryLevel = r.BatteryLevel,
                    ReactionCount = r.ReactionCount,
                    Group = r.Group.Value
                }))
                .ToList()
        };

        // ===== DTO -> НОВЫЙ мир (для загрузки) =====
        public static List<IRepositoryEntry> FromDto(WorldDto? dto)
        {
            if (dto == null)
                throw new WorldDataException("The file contains no world data.");
            if (dto.Version != CurrentVersion)
                throw new WorldDataException($"Unsupported file version {dto.Version}.");
            if (dto.Robots == null)
                throw new WorldDataException("The robot list is missing.");

            var repositories = WorldFactory.CreateEmpty();   // новый пустой мир
            var usedIds = new HashSet<Guid>();

            for (int i = 0; i < dto.Robots.Count; i++)
            {
                var d = dto.Robots[i];
                string where = $"Robot #{i + 1}";

                if (d == null)
                    throw new WorldDataException($"{where} is empty.");
                if (string.IsNullOrWhiteSpace(d.Name))
                    throw new WorldDataException($"{where} has no name.");
                if (d.Id == Guid.Empty)
                    throw new WorldDataException($"{where} ({d.Name}) has no ID.");
                if (!usedIds.Add(d.Id))
                    throw new WorldDataException($"{where} ({d.Name}) has a duplicate ID.");

                // по строке Type находим нужный репозиторий
                var repo = repositories.FirstOrDefault(r => r.Name == d.Type)
                    ?? throw new WorldDataException($"{where} ({d.Name}) has unknown type \"{d.Type}\".");

                RobotTeacher robot;
                try
                {
                    robot = repo.NewRobot(d.Name);   // правильный класс, но ещё не в репозитории
                    robot.RestoreState(d.Id, d.BatteryLevel, d.ReactionCount, d.Group);
                }
                catch (ArgumentException ex)        // например BatteryLevel = 500
                {
                    throw new WorldDataException($"{where} ({d.Name}): {ex.Message}", ex);
                }

                repo.Add(robot);   // добавляем -> реакции подключаются сами
            }

            return repositories;
        }
    }
}
