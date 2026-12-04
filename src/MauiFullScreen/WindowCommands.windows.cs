using Microsoft.UI.Windowing;
using Window = Microsoft.Maui.Controls.Window;

namespace MauiFullScreen;

/// <summary>
/// Provides Windows-specific window state commands.
/// </summary>
/// <remarks>Call on the UI thread after the native window is created. These commands require an overlapped presenter and do not exit full screen.</remarks>
public static class WindowsWindowExtensions
{
	/// <summary>Maximizes a window using its overlapped presenter.</summary>
	/// <param name="window">The window to maximize.</param>
	public static void Maximize(this Window window) => GetOverlappedPresenter(window).Maximize();

	/// <summary>Minimizes a window using its overlapped presenter.</summary>
	/// <param name="window">The window to minimize.</param>
	public static void Minimize(this Window window) => GetOverlappedPresenter(window).Minimize();

	/// <summary>Restores a minimized or maximized window.</summary>
	/// <param name="window">The window to restore.</param>
	public static void Restore(this Window window) => GetOverlappedPresenter(window).Restore();

	static OverlappedPresenter GetOverlappedPresenter(Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativeWindow)
		{
			throw new InvalidOperationException("The window must have a native handler before changing its state.");
		}

		return nativeWindow.AppWindow.Presenter as OverlappedPresenter
			?? throw new InvalidOperationException("Window state commands require an overlapped presenter. Exit full screen or compact overlay first.");
	}
}
