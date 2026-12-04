using Microsoft.Maui.Controls;

namespace MauiFullScreen.Tests;

public class FullScreenTests
{
	[Fact]
	public void NullWindow_IsRejected()
	{
		Assert.Throws<ArgumentNullException>(() => FullScreenWindowExtensions.IsFullScreen(null!));
		Assert.Throws<ArgumentNullException>(() => FullScreenHelper.ToggleFullScreen(null!));
		Assert.Throws<ArgumentNullException>(() => FullScreenHelper.SetFullScreen(null!, true));
		Assert.Throws<ArgumentNullException>(() => FullScreenHelper.EnableFullScreen(null!));
		Assert.Throws<ArgumentNullException>(() => FullScreenHelper.DisableFullScreen(null!));
	}

#if WINDOWS
	[Fact]
	public void WindowCommands_RejectNull()
	{
		Assert.Throws<ArgumentNullException>(() => WindowsWindowExtensions.Maximize(null!));
		Assert.Throws<ArgumentNullException>(() => WindowsWindowExtensions.Minimize(null!));
		Assert.Throws<ArgumentNullException>(() => WindowsWindowExtensions.Restore(null!));
	}
#endif

	[Fact]
	public void PlatformSpecificExtensions_AreNotAvailableOnOtherTargets()
	{
		var assembly = typeof(FullScreenHelper).Assembly;
#if WINDOWS
		Assert.NotNull(assembly.GetType("MauiFullScreen.WindowsWindowExtensions"));
		Assert.Null(assembly.GetType("MauiFullScreen.AndroidSystemBarExtensions"));
#else
		Assert.Null(assembly.GetType("MauiFullScreen.WindowsWindowExtensions"));
#if !ANDROID
		Assert.Null(assembly.GetType("MauiFullScreen.AndroidSystemBarExtensions"));
#endif
#endif
	}

#if !WINDOWS && !ANDROID && !IOS && !MACCATALYST

	[Fact]
	public void FullScreenState_IsIndependentForEachWindow()
	{
		var first = new Window();
		var second = new Window();

		Assert.False(first.IsFullScreen());
		Assert.False(second.IsFullScreen());
		first.EnableFullScreen();
		Assert.True(first.IsFullScreen());
		Assert.False(second.IsFullScreen());

		second.ToggleFullScreen();
		Assert.True(first.IsFullScreen());
		Assert.True(second.IsFullScreen());

		first.ToggleFullScreen();
		Assert.False(first.IsFullScreen());
		Assert.True(second.IsFullScreen());

		second.SetFullScreen(false);
		Assert.False(second.IsFullScreen());
	}

	[Fact]
	public void RepeatedSetFullScreen_PreservesRequestedState()
	{
		var window = new Window();
		window.SetFullScreen(true);
		window.SetFullScreen(true);
		Assert.True(window.IsFullScreen());
		window.SetFullScreen(false);
		window.SetFullScreen(false);
		Assert.False(window.IsFullScreen());
	}
#endif
}
