using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Chat.Services;

/// <summary>
/// The names of the tools the assistant may use and which role gets which. Changing the AI connection and
/// the user accounts are deliberately absent: nobody can do that through the chat.
/// </summary>
public static class ChatToolCatalog
{
    /// <summary>
    /// Public outage information; everyone, including anonymous visitors, may ask for it.
    /// </summary>
    public static readonly IReadOnlyList<string> PublicRead =
    [
        "get_overview",
        "list_regions_with_outages",
        "get_region_status",
        "get_upcoming_changes",
        "get_region_schedule"
    ];

    public static readonly IReadOnlyList<string> ModeratorRead =
    [
        "get_capacity",
        "get_factors",
        "get_algorithms",
        "get_plugins",
        "get_calculations",
        "get_settings"
    ];

    /// <summary>
    /// Changes moderators and admins may make; each one waits for the user's confirmation.
    /// </summary>
    public static readonly IReadOnlyList<string> ModeratorWrite =
    [
        "set_region_capacity",
        "set_factor_weight",
        "select_algorithm",
        "generate_schedules",
        "update_generation_settings"
    ];

    /// <summary>
    /// Helpers for writing a plugin that only admins get; they change nothing.
    /// </summary>
    public static readonly IReadOnlyList<string> AdminRead =
    [
        "get_plugin_authoring_guide",
        "check_plugin_code"
    ];

    /// <summary>
    /// Changes only admins may make; each one waits for the user's confirmation.
    /// </summary>
    public static readonly IReadOnlyList<string> AdminWrite =
    [
        "create_plugin",
        "set_plugin_enabled",
        "add_grid_sector",
        "update_grid_sector",
        "delete_grid_sector",
        "add_consumer_queue",
        "update_consumer_queue",
        "delete_consumer_queue"
    ];

    /// <summary>
    /// The tools a role may use; null is an anonymous visitor.
    /// </summary>
    public static IReadOnlyList<string> NamesFor(UserRole? role) => role switch
    {
        UserRole.Admin => [.. PublicRead, .. ModeratorRead, .. ModeratorWrite, .. AdminRead, .. AdminWrite],
        UserRole.Moderator => [.. PublicRead, .. ModeratorRead, .. ModeratorWrite],
        _ => PublicRead
    };

    public static bool IsWrite(string name) => ModeratorWrite.Contains(name) || AdminWrite.Contains(name);
}
