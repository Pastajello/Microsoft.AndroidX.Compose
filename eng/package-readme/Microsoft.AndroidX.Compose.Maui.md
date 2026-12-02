# Pastajello.AndroidX.Compose.Maui

A .NET MAUI backend for **Android** that renders MAUI pages and controls through
Jetpack Compose (Material 3): one `ComposeView` per page instead of an Android
View per control. Built on `Pastajello.AndroidX.Compose`.

```csharp
builder
    .UseMauiApp<App>()
    .UseAndroidXCompose();
```

Controls without a Compose handler fall back to the stock MAUI handler, hosted
inside the composition. For Material 3 Expressive, use
`Pastajello.AndroidX.Compose.Maui.Expressive` instead (it includes this package
and also works in multi-platform projects).

- Target: `net10.0-android`, Android API 24+, .NET MAUI 10.0.20 or later.
- Fork of [jonathanpeppers/Microsoft.AndroidX.Compose](https://github.com/jonathanpeppers/Microsoft.AndroidX.Compose).

Docs and source: https://github.com/Pastajello/Microsoft.AndroidX.Compose
