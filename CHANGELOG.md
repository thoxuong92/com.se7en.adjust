# Changelog

All notable changes to this package will be documented in this file.

## [1.0.4] - 2026-12-01
### Fixed
- In a player build the whole `Unity.Adjust` assembly was removed by managed code stripping, so on a device the Adjust provider never registered and the Adjust SDK was never started. Nothing references the assembly (the provider registers itself with `[RuntimeInitializeOnLoadMethod]`), and Unity does not read the `link.xml` shipped inside a package. The assembly is now marked `[assembly: AlwaysLinkAssembly]`.

## [1.0.3] - 2026-11-30
### Changed
- `author.name` is now `SE7EN` (was `joukyuu`), so Unity Package Manager lists the package under "Packages - SE7EN".

## [1.0.2] - 2026-11-30
### Changed
- Updated the bundled Adjust Unity SDK from 5.4.0 to 5.8.3 (native Android SDK 5.8.1, iOS SDK 5.8.2). See the [Adjust changelog](https://github.com/adjust/unity_sdk/blob/master/CHANGELOG.md) for the SDK changes.
- Minimum Unity version raised to 2022.3, as required by Adjust SDK 5.8.2+.
- Android builds now use the Unity-generated manifest: the SDK no longer copies `AdjustAndroidManifest.xml` to `Assets/Plugins/Android`, so the bundled manifest was removed.
- `AdjustSettings.asset` is no longer shipped in `SDK/Adjust/Resources`. The SDK creates it in `Assets/Adjust/Editor` when needed, so it is not included in app builds.
- The Adjust `INSTALL_REFERRER` broadcast receiver (needs `android.permission.INSTALL_PACKAGES`, rejected by Google Play) stays disabled: the new `Use Adjust Broadcast Receiver` setting defaults to off and the receiver is never added.

## [1.0.1] - 2026-11-30
### Changed
- Package renamed from `com.unity.adjust` to `com.se7en.adjust` and now depends on `com.se7en.core`. The GitHub repository was renamed to `thoxuong92/com.se7en.adjust`. First published under the new name as 1.0.0 on 2026-11-30.
- Published to the SE7EN UPM registry `https://upm.se7engames.com`. The `Publish UPM` workflow publishes every new version pushed to `main`.

### Fixed
- `AdjustEditorPreprocessor` reads the Android manifest from `Packages/com.se7en.adjust/...` (the path followed the old package name).
- Added the missing `LICENSE.meta`; Unity ignored the file when the package was installed.

## [1.0.0] - 2026-08-25
### Added
- Standardized package structure for Unity Package Manager (UPM).
- Integrated `AdjustTrackingProvider` implementing `Unity.Core.Services.Tracking.ITrackingProvider` & `Unity.Core.Services.Analytics.IAnalyticsProvider`.
- Added Impression-Level Ad Revenue logging support via `Adjust.TrackAdRevenue`.
- Added `AdjustEditorWindow` for configuration management.
- Included official Adjust Unity SDK v5.4.0 with deep linking, SKAdNetwork & IDFA support.
- Added `link.xml` for IL2CPP stripping safety.
