using Window = Microsoft.Maui.Controls.Window;

namespace MauiFullScreen;

public static partial class FullScreenHelper
{
	/// <summary>
	/// Enables full-screen mode for the specified window.
	/// </summary>
	/// <remarks>This target tracks the requested state but does not change a native window.</remarks>
	/// <param name="window">The window instance for which to track full-screen mode.</param>
	public static void EnableFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		SetTrackedFullScreen(window, true);
	}

	/// <summary>
	/// Disables full-screen mode for the specified window.
	/// </summary>
	/// <param name="window">The window instance for which to disable full-screen mode.</param>
	public static void DisableFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		SetTrackedFullScreen(window, false);
	}
}
