using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using Soenneker.Blazor.Utils.ModuleImport.Abstract;
using Soenneker.Blazor.Utils.ModuleImport.Dtos;

namespace Soenneker.Blazor.Utils.JsObjects.Tests;

internal sealed class RegistryModuleStub : IModuleImportUtil, IJSObjectReference
{
    public int Imports { get; private set; }
    public int DisposeCount { get; private set; }
    public TaskCompletionSource? Pending { get; set; }
    public bool FailDisposal { get; set; }

    public ValueTask<IJSObjectReference> GetContentModuleReference(string path, CancellationToken cancellationToken = default)
    {
        Imports++;
        return new ValueTask<IJSObjectReference>(this);
    }

    public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) =>
        InvokeAsync<T>(identifier, default, args);

    public async ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (Pending is not null)
            await Pending.Task.WaitAsync(cancellationToken);

        return (T)(object)new RegistryModuleStub();
    }

    public ValueTask DisposeAsync()
    {
        DisposeCount++;
        return FailDisposal ? ValueTask.FromException(new InvalidOperationException("Failed disposal")) : ValueTask.CompletedTask;
    }

    public ValueTask<ModuleImportItem> GetContentModule(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public ValueTask<ModuleImportItem> GetExternalModule(string url, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public ValueTask<IJSObjectReference> GetExternalModuleReference(string url, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public ValueTask<bool> DisposeContentModule(string name) => throw new NotSupportedException();
    public ValueTask<bool> DisposeExternalModule(string url) => throw new NotSupportedException();
}
