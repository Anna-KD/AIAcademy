using System;
using System.Collections.Generic;
using AIAcademy.Core.Base;

namespace AIAcademy.Core.Repositories
{
    public interface IRepositoryEntry
    {
        string Name { get; }                      // "Math", "Language"...
        Type RobotType { get; }                   // concrete robot class stored in this repository
        IEnumerable<RobotTeacher> Robots { get; }
        event Action<string>? Logged;
        void Create(string robotName);
        void Remove(RobotTeacher robot);
        RobotTeacher NewRobot(string robotName);   // только создать, НЕ добавлять
        void Add(RobotTeacher robot);               // добавить уже готового робота
    }

    public class RepositoryEntry<T> : IRepositoryEntry where T : RobotTeacher
    {
        private readonly Repository<T> _repo = new();
        private readonly Func<string, T> _factory;

        public string Name { get; }
        public Type RobotType => typeof(T);
        public IEnumerable<RobotTeacher> Robots => _repo.GetAll();
   

        public event Action<string>? Logged
        {
            add => _repo.Logged += value;
            remove => _repo.Logged -= value;
        }

        public RepositoryEntry(string name, Func<string, T> factory)
        {
            Name = name;
            _factory = factory;
        }

        public void Create(string robotName) => _repo.Add(_factory(robotName));
        public RobotTeacher NewRobot(string robotName) => _factory(robotName);

        public void Add(RobotTeacher robot)
        {
            if (robot is not T typed)
                throw new ArgumentException($"{robot.Name} is not a {typeof(T).Name}.");
            _repo.Add(typed);   // Repository<T>.Add сам подпишет робота на CrazyAction
        }
        public void Remove(RobotTeacher robot)
        {
            if (robot is T typed) _repo.Remove(typed);
        }
    }
}
