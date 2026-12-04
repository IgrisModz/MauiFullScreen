using UIKit;
using Window = Microsoft.Maui.Controls.Window;

namespace MauiFullScreen;

public static partial class FullScreenHelper
{
	/// <summary>
	/// Enables full-screen mode for the specified window.
	/// </summary>
	/// <param name="window">The window to enable full-screen mode on. Cannot be null.</param>
	public static void EnableFullScreen(this Window window)
	{
		UpdateStatusBarVisibility(window, true);
	}

	/// <summary>
	/// Disables full screen mode for the specified window.
	/// </summary>
	/// <param name="window">The window instance for which to disable full screen mode. Cannot be null.</param>
	public static void DisableFullScreen(this Window window)
	{
		UpdateStatusBarVisibility(window, false);
	}

	internal static bool GetIosFullScreen(Window window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (window.Handler?.PlatformView is not UIWindow uiWindow)
		{
			throw new InvalidOperationException("The window must have a native handler before querying full-screen state.");
		}
		if (uiWindow.RootViewController is null)
		{
			throw new InvalidOperationException("The window must have a root view controller before querying full-screen state.");
		}

		return uiWindow.RootViewController is FullScreenWrapperViewController { IsFullScreen: true };
	}

	static void UpdateStatusBarVisibility(Window window, bool isFullScreen)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (window.Handler?.PlatformView is not UIWindow uiWindow)
		{
			throw new InvalidOperationException("The window must have a native handler before changing full-screen state.");
		}

		// Si le RootViewController est déjà notre wrapper, on met à jour l'état
		if (uiWindow.RootViewController is FullScreenWrapperViewController wrapper)
		{
			wrapper.IsFullScreen = isFullScreen;
		}
		else if (uiWindow.RootViewController != null)
		{
			// Bonne pratique iOS : on enveloppe le View Controller principal de MAUI 
			// dans notre propre View Controller pour pouvoir y surcharger PrefersStatusBarHidden()
			// sans avoir à utiliser les anciennes API dépréciées de UIApplication.
			var originalRoot = uiWindow.RootViewController;
			wrapper = new FullScreenWrapperViewController(originalRoot)
			{
				IsFullScreen = isFullScreen
			};
			uiWindow.RootViewController = wrapper;
		}
		else
		{
			throw new InvalidOperationException("The window must have a root view controller before changing full-screen state.");
		}

		SetTrackedFullScreen(window, isFullScreen);
	}

	class FullScreenWrapperViewController : UIViewController
	{
		bool isFullScreen;

		public bool IsFullScreen
		{
			get => isFullScreen;
			set
			{
				if (isFullScreen != value)
				{
					isFullScreen = value;
					SetNeedsStatusBarAppearanceUpdate();
				}
			}
		}

		public FullScreenWrapperViewController(UIViewController rootViewController)
		{
			// Transfert de la hiérarchie au wrapper
			AddChildViewController(rootViewController);
			View!.AddSubview(rootViewController.View!);

			// On s'assure que la vue englobée prend tout l'espace
			rootViewController.View?.Frame = View.Bounds;
			rootViewController.View?.AutoresizingMask = UIViewAutoresizing.FlexibleWidth | UIViewAutoresizing.FlexibleHeight;

			rootViewController.DidMoveToParentViewController(this);
		}

		public override bool PrefersStatusBarHidden() => isFullScreen;

		public override UIStatusBarAnimation PreferredStatusBarUpdateAnimation => UIStatusBarAnimation.Fade;

		// Obligatoire pour forcer iOS à lire PrefersStatusBarHidden sur CETTE classe 
		// plutôt que de déléguer automatiquement aux enfants (le controlleur natif MAUI).
		public override UIViewController? ChildViewControllerForStatusBarHidden() => null;
		public override UIViewController? ChildViewControllerForStatusBarStyle() => null;
	}
}
