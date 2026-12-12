# Contributing to Snipping Tool Pro 9000

Thanks for your interest in improving Snipping Tool Pro 9000! Bug reports, ideas, documentation fixes and code are all welcome.
By participating you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Reporting bugs and requesting features

- Search the [existing issues](https://github.com/jayco413/pro9000_snipping_tool/issues) first.
- Use the issue templates; include the version, your Windows version and exact steps to reproduce.
- Security problems: **do not** open an issue; follow [SECURITY.md](SECURITY.md).

## Development setup

- Windows 10/11 x64
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (the exact feature band is pinned in `global.json`)
- Any editor; Visual Studio 2026, Rider and VS Code with C# Dev Kit all work.

```powershell
dotnet build SnippingToolPro9000.slnx -c Release -p:Platform=x64
dotnet test Tests/SnippingToolPro9000.Domain.Tests -c Release
# optional: the MSI installer (WiX 5, restored from NuGet)
dotnet build Installer/SnippingToolPro9000.Installer.wixproj -c Release
```

The app and Platform projects are x64-only (ScreenRecorderLib ships native x64 binaries), so pass
`-p:Platform=x64` when building the solution.

The build treats warnings as errors; please keep it at zero warnings.

## Branches and pull requests

- `master` holds released code; `develop` is the integration branch and the target for pull requests.
- Create a branch named `feature/<short-name>` (or `fix/<short-name>`) from `develop`.
- Keep pull requests focused on one change, add or update tests for behavior changes, and update
  `README.md` / `CHANGELOG.md` (under **Unreleased**) when user-visible behavior changes.
- CI must be green before a pull request is merged.
- Code style follows `.editorconfig`; match the surrounding code.
- User-visible changes also update the guide in `User Documentation/SnippingToolPro9000/`.

## Releases

Maintainers release by merging `develop` into `master` through a release pull request and pushing a
`vX.Y.Z` tag on `master`. Versions follow [Semantic Versioning](https://semver.org/).

## License

By contributing you agree that your contributions are licensed under the project's [MIT License](LICENSE).
