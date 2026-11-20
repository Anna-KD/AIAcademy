using System.Collections.Generic;
using AIAcademy.Core.Models;
using AIAcademy.Core.Repositories;

namespace AIAcademy.Core.Persistence
{
    // Одно место, которое знает все типы роботов и их Repository<T>
    public static class WorldFactory
    {
        public static List<IRepositoryEntry> CreateEmpty() => new()
        {
            new RepositoryEntry<MathTeacherBot>("Math", n => new MathTeacherBot(n)),
            new RepositoryEntry<LanguageTeacherBot>("Language", n => new LanguageTeacherBot(n)),
            new RepositoryEntry<ScienceTeacherBot>("Science", n => new ScienceTeacherBot(n)),
            new RepositoryEntry<HistoryTeacherBot>("History", n => new HistoryTeacherBot(n)),
            new RepositoryEntry<ArtTeacherBot>("Art", n => new ArtTeacherBot(n)),
            new RepositoryEntry<MusicTeacherBot>("Music", n => new MusicTeacherBot(n)),
            new RepositoryEntry<SportTeacherBot>("Sport", n => new SportTeacherBot(n)),
        };
    }
}