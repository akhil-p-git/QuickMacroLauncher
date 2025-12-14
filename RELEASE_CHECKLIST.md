# Release Preparation Checklist

## Pre-Release Checklist

- [x] All features implemented and tested
- [x] All bugs fixed or documented
- [ ] Version numbers updated everywhere:
    - [x] AssemblyVersion in .csproj (1.0.0.0)
    - [x] QuickMacroLauncher.json AssemblyVersion (1.0.0.0)
    - [x] CHANGELOG.md version header ([1.0.0])
- [x] Documentation complete:
    - [x] README.md
    - [x] CHANGELOG.md
    - [x] CONTRIBUTING.md
    - [x] LICENSE
- [ ] Screenshots taken and added to docs/
- [x] Icon created (48x48 PNG) - Located in Resources/icon.png
- [ ] Release build compiles without errors
- [ ] Release build tested in-game
- [ ] Git repository clean (no uncommitted changes)
- [ ] All files committed and pushed
- [ ] GitHub release created with zip
- [ ] Dalamud repo PR submitted

## Release Steps

### 1. Final Build Test
```bash
dotnet build QuickMacroLauncher/QuickMacroLauncher/QuickMacroLauncher.csproj -c Release
```

### 2. Create Release Package
Create a zip file containing:
- QuickMacroLauncher.dll (from bin/x64/Release/)
- QuickMacroLauncher.json (manifest)
- Resources/icon.png

### 3. GitHub Release
1. Go to GitHub repository
2. Click "Releases" → "Create a new release"
3. Tag: `v1.0.0`
4. Title: `Quick Macro Launcher v1.0.0`
5. Description: Copy from CHANGELOG.md
6. Attach: `QuickMacroLauncher.zip`
7. Mark as latest release
8. Publish release

### 4. Dalamud Plugin Repository Submission
1. Fork https://github.com/goatcorp/DalamudPluginsD17
2. Create `stable/QuickMacroLauncher/manifest.toml`:
   ```toml
   [plugin]
   repository = "https://github.com/yourusername/QuickMacroLauncher.git"
   owners = ["yourusername"]
   project_path = "QuickMacroLauncher"
   commit = "abc123..."  # Full commit hash of release tag
   ```
3. Submit Pull Request with title: `[New Plugin] Quick Macro Launcher`

## Post-Release Tasks

- [ ] Monitor GitHub issues for bug reports
- [ ] Monitor Dalamud Discord for feedback
- [ ] Respond to user questions
- [ ] Plan v1.1.0 features based on feedback
- [ ] Update documentation if needed
- [ ] Create development branch for next version

## Version Numbering Guide

Follow Semantic Versioning:
- **Major** (1.x.x): Breaking changes, major rewrites
- **Minor** (x.1.x): New features, non-breaking
- **Patch** (x.x.1): Bug fixes, minor improvements

Example progression:
- 1.0.0 - Initial release
- 1.0.1 - Bug fix
- 1.1.0 - New feature (drag-drop)
- 1.2.0 - New feature (macro icons)
- 2.0.0 - Major rewrite or API change

