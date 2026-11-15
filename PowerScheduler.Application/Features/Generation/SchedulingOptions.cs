namespace PowerScheduler.Application.Features.Generation;

/// <summary>
/// Fixed generation parameters from configuration (section <c>Scheduling</c>); they are not editable in the UI.
/// </summary>
public sealed class SchedulingOptions
{
    public const string SectionName = "Scheduling";
    public const int MinSlotLengthMinutes = 5;
    public const int MaxSlotLengthMinutes = 24 * 60;

    public int SlotLengthMinutes { get; set; } = 60;
}
