# Quick Macro Launcher

A Dalamud plugin for Final Fantasy XIV that provides an organized, customizable UI panel for browsing, searching, and executing in-game macros by category.

<img width="1666" height="873" alt="image" src="https://github.com/user-attachments/assets/62e8fdf6-db1e-4c5e-9c5b-b50de4415d11" />


## Features

- **Category Organization**: Organize macros into categories like Healing, DPS, Utility, and custom categories
- **Quick Search**: Instantly filter macros by name or content
- **One-Click Execution**: Execute any macro with a single click
- **Favorites**: Pin frequently-used macros to the top
- **Persistent Settings**: Your organization is saved and restored automatically
- **Import/Export**: Back up or share your category setup
- **Shareable Codes**: Copy and paste category configurations as text codes

## Installation

### From Dalamud Plugin Installer (Recommended)

1. Open the plugin installer in-game (`/xlplugins`)
2. Search for "Quick Macro Launcher"
3. Click Install

### Manual Installation

1. Download the latest release from [Releases](https://github.com/yourusername/QuickMacroLauncher/releases)
2. Extract to `%APPDATA%\XIVLauncher\installedPlugins\QuickMacroLauncher\`
3. Restart the game or reload plugins

## Usage

### Commands

| Command | Description |
|---------|-------------|
| `/qml` | Toggle the main macro launcher window |
| `/qmlconfig` | Open the settings window |

### Basic Usage

1. Type `/qml` to open the macro launcher
2. Browse or search for your macro
3. Click to execute

### Organizing Macros

1. Right-click any macro to access the context menu
2. Select "Categories" to assign the macro to one or more categories
3. Use the category dropdown to filter by category

### Favorites

- Click the star (☆) next to any macro to pin it
- Pinned macros appear at the top of the list
- Select "Favorites" from the category dropdown to see only pinned macros

### Export/Import

1. Open settings with `/qmlconfig`
2. Go to the "Import/Export" tab (or use the buttons in the main window)
3. Export to clipboard or file for backup
4. Import on another character to sync your setup

## FAQ

**Q: Why don't my macros appear?**
A: The plugin only shows macros that have a name. Make sure your macros are named in the game's macro menu.

**Q: Can I use this with controller?**
A: The plugin is designed for mouse/keyboard, but you can navigate with controller in limited fashion.

**Q: Does this work with shared macros?**
A: Yes! Both individual (0-99) and shared (100-199) macros are supported.

**Q: Will this get me banned?**
A: No. This plugin only executes macros that you've already created in-game. It does not automate gameplay or provide any unfair advantage.

## Contributing

Contributions are welcome! Please read our [Contributing Guide](CONTRIBUTING.md) first.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Acknowledgments

- [Dalamud](https://github.com/goatcorp/Dalamud) - Plugin framework
- [XIVLauncher](https://github.com/goatcorp/FFXIVQuickLauncher) - Game launcher
- The FFXIV modding community

## Support

- [GitHub Issues](https://github.com/yourusername/QuickMacroLauncher/issues) - Bug reports and feature requests
