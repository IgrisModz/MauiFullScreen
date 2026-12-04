using System.Runtime.CompilerServices;
using Window = Microsoft.Maui.Controls.Window;

namespace MauiFullScreen;

/// <summary>
/// Provides helper methods for managing full screen mode for windows.
/// </summary>
/// <remarks>This static class offers extension methods and properties to facilitate toggling and tracking full
/// screen state in windowed applications. It is intended for use with window types that support full screen
/// transitions.</remarks>
public static partial class FullScreenHelper
{
	sealed class WindowState
	{
		public bool IsFullScreen { get; set; }
	}

	static readonly ConditionalWeakTable<Window, WindowState> windowStates = [];
	static bool lastFullScreenState;

	/// <summary>
	/// Gets the last full-screen state set or observed by this helper, regardless of the window.
	/// </summary>
	[Obsolete("Use window.IsFullScreen() to query a specific window.")]
	public static bool IsFullScreen => lastFullScreenState;

	internal static bool GetTrackedFullScreen(Window window) =>
		windowStates.TryGetValue(window, out var state) && state.IsFullScreen;

	static void SetTrackedFullScreen(Window window, bool isFullScreen)
	{
		windowStates.GetOrCreateValue(window).IsFullScreen = isFullScreen;
		lastFullScreenState = isFullScreen;
	}

	/// <summary>
	/// Toggles the specified window between full screen and windowed mode.
	/// </summary>
	/// <remarks>If the window is currently in full screen mode, this method restores it to windowed mode;
	/// otherwise, it switches the window to full screen. The method has no effect if the window is already in the desired
	/// state.</remarks>
	/// <param name="window">The window instance to toggle between full screen and windowed mode. Cannot be null.</param>
	public static void ToggleFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (window.IsFullScreen())
		{
			DisableFullScreen(window);
		}
		else
		{
			EnableFullScreen(window);
		}
	}

	/// <summary>
	/// Enables or disables full-screen mode for the specified window.
	/// </summary>
	/// <param name="window">The window to modify. Cannot be null.</param>
	/// <param name="enable">true to enable full-screen mode; false to exit full-screen mode.</param>
	public static void SetFullScreen(this Window window, bool enable)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (enable)
		{
			EnableFullScreen(window);
		}
		else
		{
			DisableFullScreen(window);
		}
	}

}

/// <summary>
/// Provides per-window full-screen state queries.
/// </summary>
public static class FullScreenWindowExtensions
{
	/// <summary>
	/// Returns the full-screen state for the specified window.
	/// </summary>
	/// <remarks>On Windows and Mac Catalyst this queries the native state. On Mac Catalyst a pending transition reports its target. Other platforms report the state last applied by this helper.</remarks>
	/// <param name="window">The window to query.</param>
	/// <returns>Whether the window is in full-screen mode.</returns>
	public static bool IsFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
#if WINDOWS
		if (window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativeWindow)
		{
			throw new InvalidOperationException("The window must have a native handler before querying full-screen state.");
		}

		return nativeWindow.AppWindow.Presenter.Kind == Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen;
#elif MACCATALYST
		return FullScreenHelper.GetMacFullScreen(window);
#elif ANDROID
		return FullScreenHelper.GetAndroidFullScreen(window);
#elif IOS
		return FullScreenHelper.GetIosFullScreen(window);
#else
		return FullScreenHelper.GetTrackedFullScreen(window);
#endif
	}
}
