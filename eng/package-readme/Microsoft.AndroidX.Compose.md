# Pastajello.AndroidX.Compose

Build Android UI with **Jetpack Compose** from C# in a .NET for Android app, on
top of the official `Xamarin.AndroidX.Compose.*` bindings: a tree-style facade
and `[Composable]` methods lowered by a source generator. No Kotlin in your
project.

This is a fork of
[jonathanpeppers/Microsoft.AndroidX.Compose](https://github.com/jonathanpeppers/Microsoft.AndroidX.Compose)
(assemblies and namespaces keep the `Microsoft.AndroidX.Compose` names). It adds
Material3 1.5.0 (Material 3 Expressive) and the .NET MAUI packages
`Pastajello.AndroidX.Compose.Maui` and `Pastajello.AndroidX.Compose.Maui.Expressive`.

- Target: `net10.0-android` (apps on `net10.0-android` or later), Android API 24+.
- Material3: the package ships the Material3 **1.5.0** Java library from Google
  Maven in place of the 1.4 one referenced by the `Xamarin.AndroidX.Compose.Material3`
  binding (`MicrosoftAndroidXComposeMaterial3Version`).

Docs, samples and source: https://github.com/Pastajello/Microsoft.AndroidX.Compose
