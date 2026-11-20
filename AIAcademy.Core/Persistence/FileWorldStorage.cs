using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AIAcademy.Core.Persistence
{
    // File-based storage: delegates to the JSON or XML implementation by file extension.
    public class FileWorldStorage : IWorldStorage
    {
        private readonly JsonWorldStorage _json;
        private readonly XmlWorldStorage _xml;

        public FileWorldStorage(JsonWorldStorage json, XmlWorldStorage xml)
        {
            _json = json;
            _xml = xml;
        }

        private IWorldStorage Select(string path) =>
            Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".json" => _json,
                ".xml" => _xml,
                var ext => throw new WorldDataException($"Unsupported file type \"{ext}\". Use .json or .xml.")
            };

        public Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
            => Select(path).SaveAsync(world, path, token);

        public Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
            => Select(path).LoadAsync(path, token);
    }
}