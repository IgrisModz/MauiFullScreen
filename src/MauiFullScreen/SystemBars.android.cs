using Window = Microsoft.Maui.Controls.Window;

namespace MauiFullScreen;

/// <summary>
/// Provides Android-specific system bar commands.
/// </summary>
/// <remarks>Call on the UI thread after the window is attached. Exit full screen before using these commands, and show individually hidden bars before entering full screen.</remarks>
public static class AndroidSystemBarExtensions
{
	/// <summary>Hides the status bar.</summary>
	/// <param name="window">The window to modify.</param>
	public static void HideStatusBar(this Window window) => FullScreenHelper.SetSystemBarVisibility(window, true, false);

	/// <summary>Shows the status bar.</summary>
	/// <param name="window">The window to modify.</param>
	public static void ShowStatusBar(this Window window) => FullScreenHelper.SetSystemBarVisibility(window, true, true);

	/// <summary>Hides the navigation bar.</summary>
	/// <param name="window">The window to modify.</param>
	public static void HideNavigationBar(this Window window) => FullScreenHelper.SetSystemBarVisibility(window, false, false);

	/// <summary>Shows the navigation bar.</summary>
	/// <param name="window">The window to modify.</param>
	public static void ShowNavigationBar(this Window window) => FullScreenHelper.SetSystemBarVisibility(window, false, true);
}
