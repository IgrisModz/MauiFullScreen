using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Foundation;
using ObjCRuntime;
using UIKit;
using Window = Microsoft.Maui.Controls.Window;

namespace MauiFullScreen;

public static partial class FullScreenHelper
{
	[LibraryImport("/usr/lib/libobjc.dylib", StringMarshalling = StringMarshalling.Utf8)]
	private static partial nint objc_getClass(string name);

	[LibraryImport("/usr/lib/libobjc.dylib", StringMarshalling = StringMarshalling.Utf8)]
	private static partial nint sel_registerName(string name);

	[LibraryImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	private static partial nint objc_msgSend(nint receiver, nint selector);

	[LibraryImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	private static partial void objc_msgSend_Void(nint receiver, nint selector, nint arg1);

	[LibraryImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	private static partial nuint objc_msgSend_nuint(nint receiver, nint selector);

	const nuint nsWindowStyleMaskFullScreen = 1 << 14;
	static readonly ConditionalWeakTable<Window, MacFullScreenState> macWindowStates = [];

	sealed class MacFullScreenState
	{
		public nint NativeWindow;
		public bool Transitioning;
		public bool Target;
		public readonly List<NSObject> Observers = [];
	}

	/// <summary>Requests full-screen mode for the main window.</summary>
	/// <remarks>
	/// Mac Catalyst does not expose a documented mapping from a UIWindow to its NSWindow. Only a single,
	/// key MAUI window is supported, and the AppKit main window must also be key. This is a conservative
	/// assumption, not a guaranteed native identity mapping. The tracked state is the requested state until
	/// AppKit reports completion; external changes are reflected only while notifications are observed.
	/// A conflicting request during a transition is rejected. If AppKit never reports completion, requests
	/// remain blocked until the window is destroyed. A transition that began before observation cannot be
	/// detected until a notification arrives. Call on the main thread.
	/// </remarks>
	/// <param name="window">The main window to enable full-screen mode on.</param>
	public static void EnableFullScreen(this Window window) => SetFullScreenState(window, true);

	/// <summary>Requests that the main window leave full-screen mode.</summary>
	/// <remarks>See <see cref="EnableFullScreen(Window)"/> for Mac Catalyst limitations.</remarks>
	/// <param name="window">The main window to restore.</param>
	public static void DisableFullScreen(this Window window) => SetFullScreenState(window, false);

	// Before observation begins, the style mask is the only available indication of native state.
	internal static bool GetMacFullScreen(Window window)
	{
		var state = GetMacWindowState(window);
		var isFullScreen = state.Transitioning ? state.Target : ReadMacFullScreen(state.NativeWindow);
		SetTrackedFullScreen(window, isFullScreen);
		return isFullScreen;
	}

	static void SetFullScreenState(Window window, bool wantFullScreen)
	{
		var state = GetMacWindowState(window);
		if (state.Transitioning)
		{
			if (state.Target != wantFullScreen)
			{
				throw new InvalidOperationException("A full-screen transition is already in progress.");
			}
			return;
		}

		var isFullScreen = ReadMacFullScreen(state.NativeWindow);
		SetTrackedFullScreen(window, isFullScreen);
		if (isFullScreen == wantFullScreen)
		{
			return;
		}

		state.Transitioning = true;
		state.Target = wantFullScreen;
		try
		{
			objc_msgSend_Void(state.NativeWindow, sel_registerName("toggleFullScreen:"), 0);
			// Notifications may arrive synchronously, so do not overwrite a completed transition.
			if (state.Transitioning)
			{
				SetTrackedFullScreen(window, wantFullScreen);
			}
		}
		catch
		{
			state.Transitioning = false;
			throw;
		}
	}

	static bool ReadMacFullScreen(nint nsWindow) =>
		(objc_msgSend_nuint(nsWindow, sel_registerName("styleMask")) & nsWindowStyleMaskFullScreen) != 0;

	static MacFullScreenState GetMacWindowState(Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (!MainThread.IsMainThread)
		{
			throw new InvalidOperationException("Full-screen state must be accessed on the main thread.");
		}

		var windows = Application.Current?.Windows;
		if (windows == null || windows.Count == 0 || !ReferenceEquals(windows[0], window))
		{
			throw new NotSupportedException("Mac Catalyst full-screen mode supports only the main MAUI window.");
		}
		if (windows.Count != 1)
		{
			throw new NotSupportedException("Mac Catalyst full-screen mode requires exactly one MAUI window.");
		}
		if (window.Handler?.PlatformView is not UIWindow uiWindow || !uiWindow.IsKeyWindow)
		{
			throw new InvalidOperationException("The main window must have a native handler and be the key window.");
		}

		var nsApp = objc_msgSend(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
		var nsWindow = objc_msgSend(nsApp, sel_registerName("mainWindow"));
		if (nsWindow == 0 || objc_msgSend(nsApp, sel_registerName("keyWindow")) != nsWindow)
		{
			throw new InvalidOperationException("The AppKit main window must also be the key window.");
		}

		var state = macWindowStates.GetValue(window, _ => ObserveMacWindow(window, nsWindow));
		if (state.NativeWindow != nsWindow)
		{
			throw new InvalidOperationException("The AppKit main window has changed; its identity cannot be verified.");
		}
		return state;
	}

	static MacFullScreenState ObserveMacWindow(Window window, nint nsWindow)
	{
		var nativeWindow = Runtime.GetNSObject(nsWindow)
			?? throw new InvalidOperationException("The AppKit main window is unavailable.");
		var state = new MacFullScreenState { NativeWindow = nsWindow };
		var weakWindow = new WeakReference<Window>(window);
		var center = NSNotificationCenter.DefaultCenter;

		void Observe(string name, bool target, bool completed)
		{
			state.Observers.Add(center.AddObserver(new NSString(name), _ =>
			{
				state.Target = target;
				state.Transitioning = !completed;
				if (completed && weakWindow.TryGetTarget(out var trackedWindow))
				{
					SetTrackedFullScreen(trackedWindow, target);
				}
			}, nativeWindow));
		}

		Observe("NSWindowWillEnterFullScreenNotification", true, false);
		Observe("NSWindowDidEnterFullScreenNotification", true, true);
		Observe("NSWindowWillExitFullScreenNotification", false, false);
		Observe("NSWindowDidExitFullScreenNotification", false, true);
		window.Destroying += (_, _) =>
		{
			foreach (var observer in state.Observers)
			{
				center.RemoveObserver(observer);
			}
			state.Observers.Clear();
			macWindowStates.Remove(window);
		};
		return state;
	}
}
