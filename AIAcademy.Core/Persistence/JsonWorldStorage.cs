using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AIAcademy.Core.Persistence
{
    public class JsonWorldStorage : IWorldStorage
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true   // human-readable output
        };

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);

            // Write to a temporary file first so a failed save does not overwrite the existing file.
            string tempPath = path + ".tmp";
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, world, Options, token);
            }
            File.Move(tempPath, path, overwrite: true);
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            await using var stream = File.OpenRead(path);
            try
            {
                var world = await JsonSerializer.DeserializeAsync<WorldDto>(stream, Options, token);
                return world ?? throw new WorldDataException("The JSON file contains no world data.");
            }
            catch (JsonException ex)
            {
                // Malformed JSON or values of the wrong type
                throw new WorldDataException($"Invalid JSON file: {ex.Message}", ex);
            }
        }
    }
}
