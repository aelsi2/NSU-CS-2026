using System.Threading;
using System.Threading.Tasks;
using IotSystem.Protocol;

namespace IotSystem.Client.Model;

public interface IConnectionFactory
{
    Task<Connection> CreateAsync(CancellationToken cancellationToken = default);
}