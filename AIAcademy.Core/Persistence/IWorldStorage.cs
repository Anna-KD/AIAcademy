using System.Threading;
using System.Threading.Tasks;

namespace AIAcademy.Core.Persistence
{
    // Storage contract shared by the JSON, XML and database implementations.
    public interface IWorldStorage
    {
        Task SaveAsync(WorldDto world, string path,
            CancellationToken token = default);

        Task<WorldDto> LoadAsync(string path,
            CancellationToken token = default);
    }
}