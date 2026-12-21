using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using Soenneker.Blazor.Utils.JsObjects.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Blazor.Utils.JsObjects.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class JsObjectRegistryTests : HostedUnitTest
{
    private readonly IJsObjectRegistry _blazorlibrary;

    public JsObjectRegistryTests(Host host) : base(host)
    {
        _blazorlibrary = Resolve<IJsObjectRegistry>(true);
    }

    [Test]
    public async Task Cancelled_waiter_does_not_retire_a_busy_module(CancellationToken cancellationToken)
    {
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var module = new RegistryModuleStub { Pending = pending };
        await using var registry = new JsObjectRegistry(module);
        using var cancellation = new CancellationTokenSource();
        ValueTask<IJSObjectReference> first = registry.Get("path", "a", cancellationToken);
        ValueTask<IJSObjectReference> waiting = registry.Get("path", "b", cancellation.Token);
        cancellation.Cancel();

        try
        {
            await waiting;
            throw new Exception("Expected the queued request to be cancelled.");
        }
        catch (OperationCanceledException ex) when (ex.CancellationToken.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            pending.TrySetResult();
        }

        if (!ReferenceEquals(await first, await registry.Get("path", "a", cancellationToken)) || module.Imports != 1)
            throw new Exception("The active export was lost after cancellation.");
    }

    [Test]
    public async Task Concurrent_reads_share_one_export(CancellationToken cancellationToken)
    {
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var module = new RegistryModuleStub { Pending = pending };
        await using var registry = new JsObjectRegistry(module);
        ValueTask<IJSObjectReference> first = registry.Get("path", "a", cancellationToken);
        ValueTask<IJSObjectReference> second = registry.Get("path", "a", cancellationToken);
        pending.SetResult();

        if (!ReferenceEquals(await first, await second) || module.Imports != 1)
            throw new Exception("The export was created twice.");
    }

    [Test]
    public async Task Removing_first_export_preserves_other_exports(CancellationToken cancellationToken)
    {
        await using var module = new RegistryModuleStub();
        await using var registry = new JsObjectRegistry(module);
        var first = (RegistryModuleStub)await registry.Get("path", "a", cancellationToken);
        var second = (RegistryModuleStub)await registry.Get("path", "b", cancellationToken);
        if (!await registry.RemoveObject("path", "a") || first.DisposeCount != 1)
            throw new Exception("The first export was not disposed exactly once.");

        var third = (RegistryModuleStub)await registry.Get("path", "c", cancellationToken);
        if (!ReferenceEquals(second, await registry.Get("path", "b", cancellationToken)) || module.Imports != 3)
            throw new Exception("Removing the first export invalidated a different export.");

        third.FailDisposal = true;
        try
        {
            await registry.RemoveObjectsForModule("path", cancellationToken);
            throw new Exception("Expected disposal failure.");
        }
        catch (AggregateException exception) when (exception.InnerExceptions.Count == 1)
        {
            if (first.DisposeCount != 1 || second.DisposeCount != 1 || third.DisposeCount != 1)
                throw new Exception("Every export must be disposed exactly once.");
        }

        if (await registry.RemoveObjectsForModule("path", cancellationToken))
            throw new Exception("An empty module was retained.");
    }
}
