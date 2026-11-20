using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace AIAcademy.Core.Persistence
{
    // Весь мир: версия формата + список роботов
    [XmlRoot("World")]
    public class WorldDto
    {
        public int Version { get; set; } = 1;
        public DateTime SavedAtUtc { get; set; }

        [XmlArray("Robots")]
        [XmlArrayItem("Robot")]
        public List<RobotDto> Robots { get; set; } = new();
    }

    // Один робот: только данные, без событий и логики
    public class RobotDto
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = "";      // "Math", "Art"... — по нему восстановим нужный класс
        public string Name { get; set; } = "";
        public int BatteryLevel { get; set; }
        public int ReactionCount { get; set; }
        public string Group { get; set; } = "Default";
    }
}
