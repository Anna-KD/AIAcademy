using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace AIAcademy.Core.Persistence
{
    public class XmlWorldStorage : IWorldStorage
    {
        // Creating an XmlSerializer is expensive, so one instance is reused.
        private static readonly XmlSerializer Serializer = new(typeof(WorldDto));

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);

            // XmlSerializer has no async API: serialize to memory, then write the file asynchronously.
            using var buffer = new MemoryStream();
            Serializer.Serialize(buffer, world);

            string tempPath = path + ".tmp";
            await File.WriteAllBytesAsync(tempPath, buffer.ToArray(), token);
            File.Move(tempPath, path, overwrite: true);
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            byte[] bytes = await File.ReadAllBytesAsync(path, token);

            try
            {
                using var buffer = new MemoryStream(bytes);
                return Serializer.Deserialize(buffer) as WorldDto
                    ?? throw new WorldDataException("The XML file contains no world data.");
            }
            catch (InvalidOperationException ex)
            {
                // XmlSerializer reports the actual cause in InnerException.
                string reason = ex.InnerException?.Message ?? ex.Message;
                throw new WorldDataException($"Invalid XML file: {reason}", ex);
            }
        }
    }
}