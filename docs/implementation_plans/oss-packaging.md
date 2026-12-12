# OSS packaging: Snipping Tool Pro 9000

## Objective

Make `jayco413/pro9000_snipping_tool` a properly packaged, public, MIT-licensed open-source project (December 2026
repo reorganization; the owner's cross-repo notes live outside this repository): full-history secret scan,
removal of third-party branding claims and "clone of" wording, OSS community files, CI, a tag-triggered release
workflow (self-contained win-x64 zip + MSI), a first public release `v1.0.0`, and the visibility flip.

## Branch and workspace

- Branch: `feature/oss-packaging` from `develop`.
- Workspace: the solution workspace folder described by the shared guidelines (outside the repository).

## Applicability Summary

- [x] Applicable - `AGENTS.md`: replaced the long local copy (which pointed at in-repo `Guidelines/` copies) with the minimal pointer to the shared guidelines used by the other repos.
- [x] Applicable - `CHECKIN_GUIDELINES.md`: feature -> develop PR, review, release -> master, sync-back.
- [x] Not applicable - `MODEL_DELEGATION_GUIDELINES.md`: no OpenCode Task tool in this Claude Code session (tooling limitation). The session also may not start sub-agents, so the review is a documented stricter self-review posted as PR threads.
- [x] Applicable - `IMPLEMENTATION_PLAN_GUIDELINES.md`: this file.
- [x] Applicable - `CSHARP_GUIDELINES.md`: comment-only C# edits (wording).
- [x] Applicable - `DESKTOP_WPF_GUIDELINES.md` / `Project Specific Guidelines/WPF_DESKTOP_GUIDELINES.md`: one UI string (Settings description) reworded; no layout or behavior change.
- [x] Not applicable - `JAVA_DESKTOP_GUIDELINES.md`: no Java.
- [x] Applicable - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: new `Directory.Build.props` (Company, Copyright, license, version 1.0.0).
- [x] Not applicable - `JAVASCRIPT_GUIDELINES.md`, `CSS_GUIDELINES.md`, `HTML_FRONTEND_GUIDELINES.md`, `WEB_DEVELOPMENT_GUIDELINES.md`: no web code.
- [x] Not applicable - `DATABASE_GUIDELINES.md`: no database.
- [x] Applicable - `USER_DOCUMENTATION_GUIDELINES.md`: user docs reworded; comparison page renamed.
- [x] Not applicable - `SAVE_FILE_GUIDELINES.md`: no save-format change.
- [x] Applicable - `SOLUTION_STRUCTURE_GUIDELINES.md`: solution folders updated (Guidelines copies removed, Pipelines folder added).
- [x] Applicable - `WINDOWS_INSTALLER_GUIDELINES.md`: MSI Manufacturer changed to the publisher; built in CI and attached to releases. UpgradeCode unchanged.

## Checklist

- [x] [Model: anthropic/claude-opus-5-5] gitleaks full-history scan (all refs) + manual grep: no secrets. History notes recorded in Deviations.
- [x] [Model: anthropic/claude-opus-5-5] Trademark/wording cleanup in docs, UI string, comments, GitHub description; icon review.
- [x] [Model: anthropic/claude-opus-5-5] LICENSE, README, CONTRIBUTING, SECURITY, CODE_OF_CONDUCT, CHANGELOG, .editorconfig, Directory.Build.props.
- [x] [Model: anthropic/claude-opus-5-5] Issue/PR templates, Dependabot, CI, release workflow.
- [x] [Model: anthropic/claude-opus-5-5] PR #20 to develop (self-review threads Code Review 001-002), release PR #21 to master, sync-back PR #25.
- [x] [Model: anthropic/claude-opus-5-5] Owner portability rule: PR #29 removed absolute paths from docs.
- [x] [Model: anthropic/claude-opus-5-5] Portability gate: `tools/Test-Portability.ps1` + `.portability-allow`, run in CI before restore; SECURITY/CODE_OF_CONDUCT re-copied without a personal e-mail; LF `.sha256` files.
- [x] [Model: anthropic/claude-opus-5-5] Dependabot PRs #22, #23, #26, #28 merged on green; #24, #27 asked to rebase.
- [x] [Model: anthropic/claude-opus-5-5] Release PR #31 to master, sync-back #32; tag `v1.0.0`; release workflow run 49028916233 green; zip checksum verified, contents and exe version (1.0.0+88b9169, Slade Digital, LLC) checked. Dependabot alerts + security updates enabled.
- [x] [Model: anthropic/claude-opus-5-5] Republish with a fresh single-commit history (owner decision: the old history contained commit e-mails other than the public identity). Full history, PR and release exports archived privately; the GitHub repository was deleted and recreated under the same name. PR numbers and run IDs above refer to the archived history.
- [x] [Model: anthropic/claude-opus-5-5] Independent review of #1 and follow-up #2; release #3, sync-back #4; gitleaks, author and portability checks on every commit; `v1.0.0` re-tagged on the new `master`, release run 49036929539 rebuilt the release (zip and MSI checksums verified); flip public; enable secret scanning, push protection, Dependabot alerts and updates, private vulnerability reporting.

## Code paths and validation

| Path | Verification |
|---|---|
| Comments in Domain/Platform/App C# | build (0 warnings) + Domain tests |
| `Views/SettingsWindow.xaml` description text | build; string-only change |
| `Installer/Package.wxs` Manufacturer | MSI build locally and in release workflow |
| `.github/workflows/*.yml` | GitHub Actions runs on PR, master and `v1.0.0` tag |

## Validation record

Affected areas: back end (C# comments, project metadata), WPF UI text (one string), installer metadata, docs, CI.

- `dotnet build SnippingToolPro9000.slnx -c Release -p:Platform=x64`: 0 warnings, 0 errors.
- `dotnet test Tests/SnippingToolPro9000.Domain.Tests -c Release`: 238 passed.
- `dotnet build Installer/SnippingToolPro9000.Installer.wixproj -c Release`: MSI built, 0 warnings.
- Release-notes extraction script run locally against `CHANGELOG.md`: returns the 1.0.0 section.

## Deviations

- Version: the private builds were 0.1.0-0.2.2 (no tags). The first public release is `1.0.0`, now declared once
  in `Directory.Build.props` (removed from the app csproj); the release workflow fails if the tag and
  `<Version>` disagree, because the MSI publishes the app in a separate `dotnet publish` that would not see
  command-line version overrides.
- Icons: `Assets/AppIcon*.png/.ico` and `TrayIcon*` were reviewed. They are original artwork (scissors over a
  dashed selection with orange corner brackets, "Pro 9000" badge) and do not reproduce the operating system tool's
  icon, so they were kept.
- History: replaced by a fresh single-commit history at the public republish (see the checklist); the earlier
  history is archived privately by the maintainer.
- Independent review: this session cannot start sub-agents, so the review is a stricter self-review posted as
  `Code Review NNN` PR threads (documented fallback per `CHECKIN_GUIDELINES.md`).

## Lessons Learned

- Removing a public-facing trademark claim also means checking code comments, project-specific guidelines and installer metadata, not only README/UI; a repo-wide grep for the third-party product name is the fastest check.

## Commits / PRs

- Pending.
