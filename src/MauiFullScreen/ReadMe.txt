MauiFullScreen

MauiFullScreen manages full-screen mode for .NET MAUI applications targeting .NET 10 and .NET 11.

Use the extension methods on the UI thread after the window's native handler is ready:

using MauiFullScreen;

Window?.EnableFullScreen();
Window?.DisableFullScreen();
Window?.ToggleFullScreen();
Window?.SetFullScreen(true);
bool isFullScreen = Window?.IsFullScreen() ?? false;

Full-screen state is tracked per window. The global FullScreenHelper.IsFullScreen property is obsolete.
Android system-bar commands are only available on Android; wrap calls in #if ANDROID.
Windows window commands are only available on Windows and require an OverlappedPresenter.

See the package README or https://github.com/IgrisModz/MauiFullScreen for platform details and migration guidance.