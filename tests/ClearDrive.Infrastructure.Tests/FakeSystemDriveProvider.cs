using ClearDrive.Infrastructure.Storage;

namespace ClearDrive.Infrastructure.Tests;

/// <summary>
/// Deterministic in-memory test double for <see cref="ISystemDriveProvider"/>.
/// Avoids depending on any physical drives present on the developer or CI machine.
/// </summary>
internal sealed class FakeSystemDriveProvider : ISystemDriveProvider
{
    private readonly Func<CancellationToken, IReadOnlyList<SystemDriveProbe>> _factory;

    public FakeSystemDriveProvider(params SystemDriveProbe[] probes)
        : this(_ => probes)
    {
    }

    public FakeSystemDriveProvider(Func<CancellationToken, IReadOnlyList<SystemDriveProbe>> factory)
    {
        _factory = factory;
    }

    public int InvocationCount { get; private set; }

    public IReadOnlyList<SystemDriveProbe> EnumerateDrives(CancellationToken cancellationToken = default)
    {
        InvocationCount++;
        cancellationToken.ThrowIfCancellationRequested();
        return _factory(cancellationToken);
    }
}
