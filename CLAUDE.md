@AGENTS.md

## Build and test

The app and Platform projects require an explicit x64 platform (ScreenRecorderLib ships native x64 binaries).

```
dotnet build SnippingToolPro9000.slnx -c Release -p:Platform=x64
dotnet test Tests/SnippingToolPro9000.Domain.Tests
```

The installer is not part of the solution build (it publishes the app itself). Build it on its own:

```
dotnet build Installer/SnippingToolPro9000.Installer.wixproj -c Release
```

Output: `Installer/bin/Release/SnippingToolPro9000-Setup.msi` (self-contained, per-machine, WiX 5).

Project-specific conventions are in `Project Specific Guidelines/WPF_DESKTOP_GUIDELINES.md`.

Bump `<Version>`/`<FileVersion>` in `Directory.Build.props` and add a `CHANGELOG.md` section for every release; the MSI takes its version from the app. Pushing a `vX.Y.Z` tag on `master` runs `.github/workflows/release.yml`, which builds the zip and MSI and creates the GitHub Release.
