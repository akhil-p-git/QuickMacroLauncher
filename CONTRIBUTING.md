# Contributing to Quick Macro Launcher

Thank you for your interest in contributing!

## Getting Started

### Prerequisites

- Visual Studio 2022 or VS Code with C# extension
- .NET 8.0 SDK
- XIVLauncher with Dalamud

### Building from Source

1. Clone the repository
   ```bash
   git clone https://github.com/yourusername/QuickMacroLauncher.git
   ```

2. Open in Visual Studio or VS Code

3. Build the project
   ```bash
   dotnet build
   ```

4. Copy the output DLL to your Dalamud devPlugins folder:
   ```
   %APPDATA%\XIVLauncher\devPlugins\QuickMacroLauncher\
   ```

5. Enable "Dev Plugins" in Dalamud settings

### Development Workflow

1. Make your changes
2. Build and test in-game
3. Check Dalamud log for errors (`/xllog`)
4. Submit a pull request

## Code Style

- Use C# 12 features where appropriate
- Follow Microsoft C# naming conventions
- Use meaningful variable and method names
- Add XML documentation for public methods
- Keep methods small and focused

## Pull Request Process

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

### PR Checklist

- [ ] Code builds without errors
- [ ] Tested in-game
- [ ] No new warnings
- [ ] Documentation updated if needed
- [ ] CHANGELOG updated

## Bug Reports

Use the GitHub issue template and include:
- Steps to reproduce
- Expected vs actual behavior
- Plugin version
- Dalamud version
- Screenshots if applicable

## Feature Requests

Open an issue with:
- Clear description of the feature
- Use case / why it's needed
- Any implementation ideas

## Questions?

Open a discussion on GitHub or reach out on Discord.

