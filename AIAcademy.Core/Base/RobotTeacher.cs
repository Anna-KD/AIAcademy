using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Linq;
using AIAcademy.Core.Events;
using AIAcademy.Core.ValueObjects;

namespace AIAcademy.Core.Base
{
    public abstract class RobotTeacher : INotifyPropertyChanged
    {
        public string Name { get; }


        public abstract string TypeName { get; }


        private int _batteryLevel;
        public int BatteryLevel
        {
            get => _batteryLevel;
            protected set => SetProperty(ref _batteryLevel, Math.Clamp(value, 0, 100));
        }


        private int _reactionCount;
        public int ReactionCount
        {
            get => _reactionCount;
            private set => SetProperty(ref _reactionCount, value);
        }

        public RobotTeacher(string name)
        {
            if (!IsValidName(name))
            {
                throw new ArgumentException("Name cannot be empty or contain only digits.");
            }

            Name = name;
            BatteryLevel = 100;
        }
        // Domain rule: a robot name cannot be empty or consist only of digits.
        public static bool IsValidName(string? name) =>
            !string.IsNullOrWhiteSpace(name) && !name.Trim().All(char.IsDigit);
        public virtual string Teach()
        {
            if (BatteryLevel < 10)
            {
                return $"{Name} has insufficient battery to teach.";
            }

            BatteryLevel -= 10;
            return $"{Name} teaches a lesson.";
        }

        public abstract string CrazyAction();
        public virtual string Welcome(RobotTeacher newRobot)
        {
            return $"{Name} welcomes {newRobot.Name} to AI Academy.";
        }
        public virtual string Goodbye(RobotTeacher robot)
        {
            return $"{Name} says goodbye to {robot.Name}.";
        }

        // Репозиторий вызывает этот метод: он считает реакцию,
        // а потом спрашивает конкретного робота, как тот реагирует.
        public string HandleCrazyAction(RobotTeacher actor)
        {
            ReactionCount++;
            return ReactToCrazyAction(actor);
        }
        public virtual string ReactToCrazyAction(RobotTeacher robot)
        {

            BatteryLevel -= 2;
            return $"{Name} reacts to {robot.Name}'s crazy action.";
        }

        public event EventHandler<RobotEventArgs>? CrazyActionPerformed;
        protected void OnCrazyActionPerformed()
        {
            CrazyActionPerformed?.Invoke(
                this,
                new RobotEventArgs(this));
        }


        public event PropertyChangedEventHandler? PropertyChanged;

        protected void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (Equals(field, value)) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    
    // Стабильный ID: создаётся один раз и сохраняется в файл/БД
public Guid Id { get; private set; } = Guid.NewGuid();

        // Группа (класс/смена), которую можно менять
        private GroupName _group = GroupName.Default;
        public GroupName Group
        {
            get => _group;
            private set => SetProperty(ref _group, value);   // changed only through ChangeGroup
        }

        // Domain method: the only way to move a robot to another group.
        public void ChangeGroup(GroupName newGroup)
        {
            ArgumentNullException.ThrowIfNull(newGroup);
            Group = newGroup;
        }

        // Вызывается только при загрузке: возвращает сохранённое состояние
        public void RestoreState(Guid id, int batteryLevel, int reactionCount, string group)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("Id cannot be empty.");
            if (batteryLevel is < 0 or > 100)
                throw new ArgumentOutOfRangeException(nameof(batteryLevel));
            if (reactionCount < 0)
                throw new ArgumentOutOfRangeException(nameof(reactionCount));

            Id = id;
            BatteryLevel = batteryLevel;
            ReactionCount = reactionCount;
            Group = string.IsNullOrWhiteSpace(group) ? GroupName.Default : new GroupName(group);
        }
    }
}