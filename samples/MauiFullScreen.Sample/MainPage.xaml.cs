namespace MauiFullScreen.Sample;

public partial class MainPage : ContentPage
{
#if ANDROID
	bool statusBarHidden, navigationBarHidden;
#endif

	public MainPage()
	{
		InitializeComponent();

		SafeAreaEdges = SafeAreaEdges.Default;
		MainRoot.SafeAreaEdges = SafeAreaEdges.Default;
		Loaded += (_, _) =>
		{
			if (Window is { } window)
			{
				var isFullScreen = window.IsFullScreen();
				FullScreenBtn.Text = $"FullScreen {(isFullScreen ? "[On]" : "[Off]")}";
#if ANDROID
				StatusBarBtn.IsEnabled = !isFullScreen;
				NavigationBarBtn.IsEnabled = !isFullScreen;
#elif WINDOWS
				MaximizeBtn.IsEnabled = !isFullScreen;
				MinimizeBtn.IsEnabled = !isFullScreen;
				RestoreBtn.IsEnabled = !isFullScreen;
#endif
			}
		};

#if WINDOWS
		static Button? CreateButton(string text)
		{
			if (Application.Current?.Resources.TryGetValue("TitleBarButton", out var titleBarButton) == true && titleBarButton is Style titleBarButtonStyle)
			{
				var btn = new Button
				{
					Text = text,
					Style = titleBarButtonStyle
				};
				return btn;
			}
			return null;
		}

		var backBtn = CreateButton("\uE72B");
		var forwardBtn = CreateButton("\uE72A");
		var reloadBtn = CreateButton("\uE72C");

		backBtn?.Clicked += (s, e) => GoBack();
		forwardBtn?.Clicked += (s, e) => GoForward();
		reloadBtn?.Clicked += (s, e) => MainWebView.Reload();

		Loaded += (s, e) =>
		{
			Window.TitleBar = new TitleBar
			{
				Content = new HorizontalStackLayout
				{
					HorizontalOptions = LayoutOptions.Start,
					VerticalOptions = LayoutOptions.Center,
					Children = 
					{
						backBtn,
						forwardBtn,
						reloadBtn
					}
				}
			};
		};
#endif

		MainWebView.Navigated += (_, _) =>
		{
			if (MainRefreshView.IsRefreshing)
			{
				MainRefreshView.IsRefreshing = false;
			}
#if WINDOWS
			backBtn?.IsEnabled = MainWebView.CanGoBack;
			forwardBtn?.IsEnabled = MainWebView.CanGoForward;
#endif
		};

		MainRefreshView.Refreshing += (_, _) => MainWebView.Reload();
#if ANDROID
		StatusBarBtn.Clicked += OnStatusBarVisibilityClicked;
		NavigationBarBtn.Clicked += OnNavigationBarVisibilityClicked;
#elif WINDOWS
		MaximizeBtn.Clicked += (_, _) => Window?.Maximize();
		MinimizeBtn.Clicked += (_, _) => Window?.Minimize();
		RestoreBtn.Clicked += (_, _) => Window?.Restore();
#endif
		FullScreenBtn.Clicked += OnFullScreenClicked;
	}

#if ANDROID
	void OnStatusBarVisibilityClicked(object? sender, EventArgs e)
	{
		if (Window is not { } window)
		{
			return;
		}
		if (statusBarHidden)
		{
			window.ShowStatusBar();
		}
		else
		{
			window.HideStatusBar();
		}

		statusBarHidden = !statusBarHidden;
		FullScreenBtn.IsEnabled = !statusBarHidden && !navigationBarHidden;
		StatusBarBtn.Text = statusBarHidden ? "Status Bar [Hidden]" : "Status Bar [Visible]";
	}

	void OnNavigationBarVisibilityClicked(object? sender, EventArgs e)
	{
		if (Window is not { } window)
		{
			return;
		}
		if (navigationBarHidden)
		{
			window.ShowNavigationBar();
		}
		else
		{
			window.HideNavigationBar();
		}

		navigationBarHidden = !navigationBarHidden;
		FullScreenBtn.IsEnabled = !statusBarHidden && !navigationBarHidden;
		NavigationBarBtn.Text = navigationBarHidden ? "Navigation Bar [Hidden]" : "Navigation Bar [Visible]";
	}
#endif

	void OnFullScreenClicked(object? sender, EventArgs e)
	{
		if (Window is not { } window)
		{
			return;
		}

		window.ToggleFullScreen();
		var isFullScreen = window.IsFullScreen();
		SafeAreaEdges = MainRoot.SafeAreaEdges = isFullScreen
			? SafeAreaEdges.None
			: SafeAreaEdges.Default;
#if ANDROID
		StatusBarBtn.IsEnabled = !isFullScreen;
		NavigationBarBtn.IsEnabled = !isFullScreen;
#elif WINDOWS
		MaximizeBtn.IsEnabled = !isFullScreen;
		MinimizeBtn.IsEnabled = !isFullScreen;
		RestoreBtn.IsEnabled = !isFullScreen;
#endif
		FullScreenBtn.Text = isFullScreen ? "FullScreen [On]" : "FullScreen [Off]";
	}

	protected override bool OnBackButtonPressed()
	{
		return GoBack() || base.OnBackButtonPressed();
	}

	public bool GoBack()
	{
		if (MainWebView.CanGoBack)
		{
			MainWebView.GoBack();
			return true;
		}
		return false;
	}

	public bool GoForward()
	{
		if (MainWebView.CanGoForward)
		{
			MainWebView.GoForward();
			return true;
		}
		return false;
	}
}
