using Microsoft.JSInterop;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Soenneker.Blazor.Utils.JsObjects;

internal sealed class ModuleObjects
{
    internal bool Retired;
    internal readonly SemaphoreSlim Gate = new(1, 1);

    // The module gate serializes writes. Readers need an atomic name/reference pair.
    private volatile ModuleExport? _first;
    private volatile ConcurrentDictionary<string, IJSObjectReference>? _additional;

    internal bool IsEmpty => _first is null && (_additional is null || _additional.IsEmpty);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool TryGetValue(string name, [NotNullWhen(true)] out IJSObjectReference? reference)
    {
        ModuleExport? first = _first;
        if (first?.Name == name)
        {
            reference = first.Reference;
            return true;
        }

        reference = null;
        return _additional is { } others && others.TryGetValue(name, out reference);
    }

    internal void Add(string name, IJSObjectReference reference)
    {
        if (_first is null)
            _first = new ModuleExport(name, reference);
        else
            (_additional ??= new ConcurrentDictionary<string, IJSObjectReference>(1, 4, StringComparer.Ordinal))[name] = reference;
    }

    internal bool TryRemove(string name, [NotNullWhen(true)] out IJSObjectReference? reference)
    {
        if (_first is { } first && first.Name == name)
        {
            _first = null;
            reference = first.Reference;
            return true;
        }

        reference = null;
        return _additional is { } others && others.TryRemove(name, out reference);
    }

    internal ModuleExport? TakeFirst()
    {
        ModuleExport? first = _first;
        _first = null;
        return first;
    }

    internal ConcurrentDictionary<string, IJSObjectReference>? Additional => _additional;
}
