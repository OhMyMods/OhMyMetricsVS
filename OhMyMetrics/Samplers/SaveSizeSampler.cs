using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class SaveSizeSampler(IWorldManagerAPI worldManager)
    : StateSampler<long>(WorldMetrics.SaveSize)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(30);

    public override TimeSpan Delay => TimeSpan.FromSeconds(20);

    public override long Read()
    {
        var save = new FileInfo(worldManager.CurrentWorldFilepath);
        return save.Exists ? save.Length : 0;
    }
}
