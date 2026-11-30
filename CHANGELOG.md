# Changelog

All notable changes to this package will be documented in this file.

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
