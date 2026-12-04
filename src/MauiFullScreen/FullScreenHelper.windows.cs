using System.Runtime.CompilerServices;
using Microsoft.UI.Windowing;
using Window = Microsoft.Maui.Controls.Window;
using NativeWindow = Microsoft.UI.Xaml.Window;

namespace MauiFullScreen;

public static partial class FullScreenHelper
{
	static readonly ConditionalWeakTable<NativeWindow, PreviousPresenter> previousPresenters = [];

	sealed record PreviousPresenter(AppWindowPresenter Presenter, OverlappedPresenterState? State);

	/// <summary>
	/// Enables the native full-screen presenter for the specified window.
	/// </summary>
	/// <remarks>The current presenter and window state are saved so they can be restored when exiting full screen.</remarks>
	/// <param name="window">The window to be displayed in full-screen mode. Cannot be null.</param>
	public static void EnableFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (window.Handler?.PlatformView is not NativeWindow nativeWindow)
		{
			throw new InvalidOperationException("The window must have a native handler before entering full screen.");
		}

		var appWindow = nativeWindow.AppWindow;
		if (appWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen)
		{
			var presenter = appWindow.Presenter;
			var previous = new PreviousPresenter(presenter, (presenter as OverlappedPresenter)?.State);
			appWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
			previousPresenters.Remove(nativeWindow);
			previousPresenters.Add(nativeWindow, previous);
		}

		SetTrackedFullScreen(window, true);
	}

	/// <summary>
	/// Exits full-screen mode and restores the previous presenter and window state.
	/// </summary>
	/// <remarks>If no presenter was saved by this helper, the default presenter is applied instead.</remarks>
	/// <param name="window">The window instance to restore from full screen mode. Cannot be null.</param>
	public static void DisableFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (window.Handler?.PlatformView is not NativeWindow nativeWindow)
		{
			throw new InvalidOperationException("The window must have a native handler before exiting full screen.");
		}

		var appWindow = nativeWindow.AppWindow;
		if (appWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen)
		{
			if (previousPresenters.TryGetValue(nativeWindow, out var previous))
			{
				appWindow.SetPresenter(previous.Presenter);
				if (previous.Presenter is OverlappedPresenter presenter)
				{
					switch (previous.State)
					{
						case OverlappedPresenterState.Maximized:
							presenter.Maximize();
							break;
						case OverlappedPresenterState.Minimized:
							presenter.Minimize();
							break;
						case OverlappedPresenterState.Restored:
							presenter.Restore();
							break;
					}
				}
			}
			else
			{
				appWindow.SetPresenter(AppWindowPresenterKind.Default);
			}
		}

		previousPresenters.Remove(nativeWindow);
		SetTrackedFullScreen(window, false);
	}
}
