using System.Runtime.CompilerServices;
using Android.App;
using Android.Views;
using AndroidX.Core.View;
using View = Android.Views.View;
using Window = Microsoft.Maui.Controls.Window;

namespace MauiFullScreen;

public static partial class FullScreenHelper
{
	sealed class AndroidWindowState
	{
		public int DefaultSystemUiVisibility;
		public bool WasSystemBarVisible;
		public View? StatusBarOverlay;
		public View? NavigationBarOverlay;
		public Android.Views.Window? NativeWindow;
		public bool StatusBarHidden;
		public bool NavigationBarHidden;
		public int? PreviousSystemBarsBehavior;
		public int Generation;
	}

	static readonly ConditionalWeakTable<Window, AndroidWindowState> androidWindowStates = [];

	internal static bool GetAndroidFullScreen(Window window)
	{
		if (Android.OS.Looper.MyLooper() != Android.OS.Looper.MainLooper)
		{
			throw new InvalidOperationException("Full-screen state must be accessed on the UI thread.");
		}

		var nativeWindow = (window.Handler?.PlatformView as Activity)?.Window
			?? throw new InvalidOperationException("The window must have a native handler before querying full-screen state.");
		if (androidWindowStates.TryGetValue(window, out var state) && state.NativeWindow is not null && state.NativeWindow != nativeWindow)
		{
			state.Generation++;
			state.NativeWindow = null;
			state.StatusBarOverlay = null;
			state.NavigationBarOverlay = null;
			state.StatusBarHidden = false;
			state.NavigationBarHidden = false;
			state.PreviousSystemBarsBehavior = null;
			SetTrackedFullScreen(window, false);
		}
		return GetTrackedFullScreen(window);
	}

	/// <summary>
	/// Enables full-screen mode for the specified window, hiding system UI elements to provide an immersive experience.
	/// </summary>
	/// <remarks>This method is intended for use on Android platforms. It hides system UI elements such as the
	/// status and navigation bars, and adjusts display cutout settings on supported Android versions. If the window is
	/// already in full-screen mode, the method has no effect. Repeated calls are safe and will not reapply full-screen
	/// mode if it is already active.</remarks>
	/// <param name="window">The window on which to enable full-screen mode. Must not be null.</param>
	public static void EnableFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (Android.OS.Looper.MyLooper() != Android.OS.Looper.MainLooper)
		{
			throw new InvalidOperationException("Full-screen operations must run on the UI thread.");
		}

		if (GetAndroidFullScreen(window))
		{
			return;
		}

		var currentWindow = (window.Handler?.PlatformView as Activity)?.Window;
		if (currentWindow is not { DecorView: { IsAttachedToWindow: true } decorView } aWindow)
		{
			throw new InvalidOperationException("The window must have an attached native handler before entering full screen.");
		}
		if (OperatingSystem.IsAndroidVersionAtLeast(30) && decorView.RootWindowInsets is null)
		{
			throw new InvalidOperationException("Window insets are not available yet.");
		}

		var state = androidWindowStates.GetOrCreateValue(window);
		if (state.StatusBarHidden || state.NavigationBarHidden)
		{
			throw new InvalidOperationException("Show the individually hidden system bars before entering full screen.");
		}

		if (OperatingSystem.IsAndroidVersionAtLeast(28))
		{
			aWindow.Attributes?.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
		}

		ApplyHide(aWindow, decorView, state, true);

		state.NativeWindow = aWindow;
		SetTrackedFullScreen(window, true);
		var generation = ++state.Generation;
		// Delayed calls to work around aggressive OEMs (MIUI, etc.)
		foreach (var delay in (int[])[150, 500, 1000])
		{
			decorView.PostDelayed(() =>
			{
				if (state.Generation == generation && decorView.IsAttachedToWindow
					&& (window.Handler?.PlatformView as Activity)?.Window == aWindow && GetTrackedFullScreen(window))
				{
					ApplyHide(aWindow, decorView, state, false);
				}
			}, delay);
		}
	}

	/// <summary>
	/// Disables full-screen mode for the specified window if it is currently enabled.
	/// </summary>
	/// <remarks>This method has no effect if the window is not currently in full-screen mode. It must be called
	/// from a context where UI thread access is available.</remarks>
	/// <param name="window">The window instance for which to disable full-screen mode. Cannot be null.</param>
	public static void DisableFullScreen(this Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (Android.OS.Looper.MyLooper() != Android.OS.Looper.MainLooper)
		{
			throw new InvalidOperationException("Full-screen operations must run on the UI thread.");
		}

		if (!GetAndroidFullScreen(window))
		{
			return;
		}

		var currentWindow = (window.Handler?.PlatformView as Activity)?.Window;
		if (currentWindow is not { DecorView: { IsAttachedToWindow: true } decorView } aWindow)
		{
			throw new InvalidOperationException("The window must have an attached native handler before exiting full screen.");
		}

		var state = androidWindowStates.GetOrCreateValue(window);
		state.Generation++;
		RestoreSystemBars(aWindow, decorView, state);
		SetTrackedFullScreen(window, false);
	}

	internal static void SetSystemBarVisibility(Window window, bool statusBar, bool visible)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (GetAndroidFullScreen(window))
		{
			throw new InvalidOperationException("Exit full screen before changing an individual system bar.");
		}

		var currentWindow = (window.Handler?.PlatformView as Activity)?.Window;
		if (currentWindow is not { DecorView: { IsAttachedToWindow: true } decorView } aWindow)
		{
			throw new InvalidOperationException("The window must have an attached native handler before changing system bars.");
		}

		var controller = WindowCompat.GetInsetsController(aWindow, decorView)
			?? throw new InvalidOperationException("The window insets controller is unavailable.");
		var state = androidWindowStates.GetOrCreateValue(window);
		state.NativeWindow = aWindow;
		var barType = statusBar ? WindowInsetsCompat.Type.StatusBars() : WindowInsetsCompat.Type.NavigationBars();
		if (visible)
		{
			controller.Show(barType);
		}
		else
		{
			state.PreviousSystemBarsBehavior ??= controller.SystemBarsBehavior;
			controller.Hide(barType);
			controller.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
		}

		if (OperatingSystem.IsAndroidVersionAtLeast(35))
		{
			var overlay = statusBar ? state.StatusBarOverlay : state.NavigationBarOverlay;
			if (!visible)
			{
				overlay = ((ViewGroup)decorView).FindViewWithTag(statusBar ? "StatusBarOverlay" : "NavigationBarOverlay");
			}
			if (overlay is not null)
			{
				overlay.Visibility = visible ? ViewStates.Visible : ViewStates.Gone;
			}
			if (statusBar)
			{
				state.StatusBarOverlay = visible ? null : overlay;
			}
			else
			{
				state.NavigationBarOverlay = visible ? null : overlay;
			}
		}

		if (statusBar)
		{
			state.StatusBarHidden = !visible;
		}
		else
		{
			state.NavigationBarHidden = !visible;
		}
		if (!state.StatusBarHidden && !state.NavigationBarHidden && state.PreviousSystemBarsBehavior is { } behavior)
		{
			controller.SystemBarsBehavior = behavior;
			state.PreviousSystemBarsBehavior = null;
		}
	}

	static void ApplyHide(Android.Views.Window window, View decorView, AndroidWindowState state, bool capture)
	{
		var controller = WindowCompat.GetInsetsController(window, decorView);
		var barTypes = WindowInsetsCompat.Type.SystemBars() | WindowInsetsCompat.Type.NavigationBars();

		// Android 35+: Hide CommunityToolkit.Maui overlays
		if (OperatingSystem.IsAndroidVersionAtLeast(35))
		{
			var decorGroup = (ViewGroup)decorView;

			//// Hide ALL StatusBar overlays (CTK bug: multiple can exist because no tag is set)
			//foreach (var overlay in FindAllStatusBarOverlays(decorGroup))
			//{
			//	overlay.Visibility = ViewStates.Gone;
			//	if (!statusBarOverlays.Contains(overlay))
			//	{
			//		statusBarOverlays.Add(overlay);
			//	}
			//}

			if (decorGroup.FindViewWithTag("StatusBarOverlay") is { } statusOverlay)
			{
				state.StatusBarOverlay = statusOverlay;
				statusOverlay.Visibility = ViewStates.Gone;
			}

			if (decorGroup.FindViewWithTag("NavigationBarOverlay") is { } navigationOverlay)
			{
				state.NavigationBarOverlay = navigationOverlay;
				navigationOverlay.Visibility = ViewStates.Gone;
			}

			window.ClearFlags(WindowManagerFlags.DrawsSystemBarBackgrounds);
		}

		WindowCompat.SetDecorFitsSystemWindows(window, false);

		if (OperatingSystem.IsAndroidVersionAtLeast(30))
		{
			if (decorView.RootWindowInsets is not { } insets)
			{
				return;
			}

			if (capture)
			{
				state.WasSystemBarVisible = insets.IsVisible(WindowInsetsCompat.Type.NavigationBars()) || insets.IsVisible(WindowInsetsCompat.Type.StatusBars());
			}
			if (state.WasSystemBarVisible)
			{
				window.InsetsController?.Hide(WindowInsets.Type.SystemBars());
			}
		}
		else
		{
			if (capture)
			{
				state.DefaultSystemUiVisibility = (int)decorView.SystemUiFlags;
			}
			decorView.SystemUiFlags = SystemUiFlags.LayoutStable | SystemUiFlags.LayoutHideNavigation
				| SystemUiFlags.LayoutFullscreen | SystemUiFlags.HideNavigation
				| SystemUiFlags.Fullscreen | SystemUiFlags.ImmersiveSticky;
		}

		window.AddFlags(WindowManagerFlags.Fullscreen | WindowManagerFlags.LayoutNoLimits);
		window.ClearFlags(WindowManagerFlags.ForceNotFullscreen);
		controller?.Hide(barTypes);
		controller?.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
	}

	static void RestoreSystemBars(Android.Views.Window window, View decorView, AndroidWindowState state)
	{
		var controller = WindowCompat.GetInsetsController(window, decorView);
		var barTypes = WindowInsetsCompat.Type.SystemBars() | WindowInsetsCompat.Type.NavigationBars();

		if (OperatingSystem.IsAndroidVersionAtLeast(35))
		{
			window.ClearFlags(WindowManagerFlags.LayoutNoLimits);
			window.SetFlags(WindowManagerFlags.DrawsSystemBarBackgrounds, WindowManagerFlags.DrawsSystemBarBackgrounds);

			//// Restore ALL StatusBar overlays
			//foreach (var overlay in statusBarOverlays)
			//{
			//	overlay.Visibility = ViewStates.Visible;
			//}

			//statusBarOverlays.Clear();

			state.StatusBarOverlay?.Visibility = ViewStates.Visible;
			state.StatusBarOverlay = null;

			state.NavigationBarOverlay?.Visibility = ViewStates.Visible;
			state.NavigationBarOverlay = null;
		}

		if (OperatingSystem.IsAndroidVersionAtLeast(30))
		{
			if (state.WasSystemBarVisible)
			{
				window.InsetsController?.Show(WindowInsets.Type.SystemBars());
			}
		}
		else
		{
			decorView.SystemUiFlags = (SystemUiFlags)state.DefaultSystemUiVisibility;
		}

		controller?.Show(barTypes);
		controller?.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorDefault;

		window.AddFlags(WindowManagerFlags.ForceNotFullscreen);
		window.ClearFlags(WindowManagerFlags.Fullscreen | WindowManagerFlags.LayoutNoLimits);

		if (OperatingSystem.IsAndroidVersionAtLeast(28))
		{
			window.Attributes?.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.Default;
		}

		WindowCompat.SetDecorFitsSystemWindows(window, true);
	}

	#region Helpers

	///// <summary>
	///// Finds ALL StatusBarOverlays from CommunityToolkit.Maui.
	///// CTK bug: StatusBar has no tag defined, so FindViewWithTag doesn't work
	///// and a new overlay is created on each color change → multiple stacked overlays.
	///// </summary>
	//static List<View> FindAllStatusBarOverlays(ViewGroup decorGroup)
	//{
	//	var overlays = new List<View>();
	//	var resources = Platform.CurrentActivity?.Resources;
	//	if (resources is null)
	//	{
	//		return overlays;
	//	}

	//	var heightId = resources.GetIdentifier("status_bar_height", "dimen", "android");
	//	var expectedHeight = (heightId > 0 ? resources.GetDimensionPixelSize(heightId) : 0) + 3;

	//	for (var i = 0; i < decorGroup.ChildCount; i++)
	//	{
	//		if (decorGroup.GetChildAt(i) is { LayoutParameters: FrameLayout.LayoutParams { Gravity: GravityFlags.Top, Width: ViewGroup.LayoutParams.MatchParent } lp } child
	//			&& lp.Height == expectedHeight)
	//		{
	//			overlays.Add(child);
	//		}
	//	}
	//	return overlays;
	//}

	#endregion
}
