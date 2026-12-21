using Microsoft.JSInterop;

namespace Soenneker.Blazor.Utils.JsObjects;

internal sealed class ModuleExport(string name, IJSObjectReference reference)
{
    internal string Name { get; } = name;
    internal IJSObjectReference Reference { get; } = reference;
}
