namespace PowerScheduler.PluginContract;

/// <summary>
/// What a widget shows. Only the shapes below exist: the site draws them, a plugin cannot send its own markup.
/// </summary>
public abstract class WidgetContent
{
}

public enum WidgetTone
{
    Normal,
    Good,
    Warning,
    Alert
}

/// <summary>One number with a caption, for example "Temperature" / "-3 °C".</summary>
public sealed class StatWidgetContent : WidgetContent
{
    public required string Label { get; init; }

    public required string Value { get; init; }

    public string? Hint { get; init; }

    public WidgetTone Tone { get; init; } = WidgetTone.Normal;
}

/// <summary>A small table. Every row has as many cells as there are columns.</summary>
public sealed class TableWidgetContent : WidgetContent
{
    public required IReadOnlyList<string> Columns { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Rows { get; init; }
}

/// <summary>Horizontal bars, one per label.</summary>
public sealed class BarChartWidgetContent : WidgetContent
{
    public required IReadOnlyList<BarPoint> Bars { get; init; }

    /// <summary>Shown after each value, for example "MW".</summary>
    public string? Unit { get; init; }
}

public sealed class BarPoint
{
    public required string Label { get; init; }

    public required double Value { get; init; }
}

/// <summary>A paragraph of text and/or a bulleted list.</summary>
public sealed class TextWidgetContent : WidgetContent
{
    public string? Text { get; init; }

    public IReadOnlyList<string> Items { get; init; } = [];
}
