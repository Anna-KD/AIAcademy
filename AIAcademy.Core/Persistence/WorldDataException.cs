using System;

namespace AIAcademy.Core.Persistence
{
    // Thrown when saved world data is invalid or cannot be restored.
    // The message is shown to the user.
    public class WorldDataException : Exception
    {
        public WorldDataException(string message) : base(message) { }
        public WorldDataException(string message, Exception inner) : base(message, inner) { }
    }
}