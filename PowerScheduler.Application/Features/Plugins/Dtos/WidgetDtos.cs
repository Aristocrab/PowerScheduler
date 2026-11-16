using PowerScheduler.Application.Common;

namespace PowerScheduler.Application.Features.Plugins.Dtos;

public sealed class WidgetDescriptorResponse
{
    public required string Key { get; init; }

    public required LocalizedNameResponse Title { get; init; }

    /// <summary>"half", "full" or "small" (a card in the row of key figures).</summary>
    public required string Size { get; init; }

    public required Guid PluginId { get; init; }

    public required LocalizedNameResponse PluginName { get; init; }
}

public sealed class WidgetDataResponse
{
    public required string Key { get; init; }

    /// <summary>"ok", or "error" when the widget failed or took too long (the details are in the server log).</summary>
    public required string Status { get; init; }

    public WidgetContentResponse? Content { get; init; }
}

/// <summary>
/// What a widget shows. <see cref="Kind"/> says which of the other fields are used: "stat" (label, value,
/// hint, tone), "table" (columns, rows), "bars" (bars, unit) or "text" (text, items).
/// </summary>
public sealed class WidgetContentResponse
{
    public required string Kind { get; init; }

    public string? Label { get; init; }

    public string? Value { get; init; }

    public string? Hint { get; init; }

    /// <summary>"normal", "good", "warning" or "alert".</summary>
    public string? Tone { get; init; }

    public IReadOnlyList<string>? Columns { get; init; }

    public IReadOnlyList<IReadOnlyList<string>>? Rows { get; init; }

    public IReadOnlyList<WidgetBarResponse>? Bars { get; init; }

    public string? Unit { get; init; }

    public string? Text { get; init; }

    public IReadOnlyList<string>? Items { get; init; }
}

public sealed class WidgetBarResponse
{
    public required string Label { get; init; }

    public required double Value { get; init; }
}
