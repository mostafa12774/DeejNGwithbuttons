namespace DeejNG.Models
{
    /// <summary>
    /// Represents the mapping configuration for a physical button.
    /// </summary>
    public class ButtonMapping
    {
        /// <summary>
        /// Gets or sets the button index (0-based).
        /// </summary>
        public int ButtonIndex { get; set; }

        /// <summary>
        /// Gets or sets the page this mapping belongs to.
        /// 0 = first page, 1 = second page.
        /// </summary>
        public int PageIndex { get; set; }

        /// <summary>
        /// Gets or sets the action to perform when the button is pressed.
        /// </summary>
        public ButtonAction Action { get; set; } = ButtonAction.None;

        /// <summary>
        /// Gets or sets the target channel index for channel-specific actions (0-based).
        /// -1 indicates no specific channel (for global actions).
        /// </summary>
        public int TargetChannelIndex { get; set; } = -1;

        /// <summary>
        /// Gets or sets an optional parameter used by custom actions such as app paths, key names, or shell commands.
        /// </summary>
        public string CustomParameter { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a friendly name for this button mapping.
        /// </summary>
        public string FriendlyName { get; set; } = string.Empty;
    }
}
