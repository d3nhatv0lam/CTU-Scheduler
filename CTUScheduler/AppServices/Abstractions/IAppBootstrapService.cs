using System.Threading;
using System.Threading.Tasks;

namespace CTUScheduler.AppServices.Abstractions;

public interface IAppBootstrapService
{
    Task InitializeAsync(CancellationToken ct = default);
}
