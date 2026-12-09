namespace Plugin.Maui.Spine.Common;

/// <summary>
/// When a control runs its selection command. The selection event beside the command is raised for every
/// change, and its arguments say whether the user caused it.
/// </summary>
public enum SelectionCommandTrigger
{
    /// <summary>
    /// Only when the user picks in the control. A view model that sets the bound value itself, as when a page
    /// loads its saved state, does not get its own change back as a command.
    /// </summary>
    UserOnly,

    /// <summary>Every change of the selected value, by the user or from code.</summary>
    AnyChange,
}
