# LuaSTG-Editor-Sharp-Retro Folder Summary

## Top-Level Files
- `LuaSTGEditorSharp.sln` — Visual Studio solution that ties together the editor app, core library, plugins, and tests.
- `README.md`, `User Manual.md`, `Advanced Repeat Design.md`, `Unfinished Nodes.md` — project overview, user guidance, design notes, and status docs.
- `publish.bat` — one-shot publish command for the Win x64 net6.0 build.
- `.editorconfig`, `.gitattributes`, `.gitignore` — repo-wide formatting and VCS rules.
- `LICENSE` — project license text.

## Editor App and Core
- `LuaSTGEditorSharp` — main WPF editor UI: `LuaSTGEditorSharp\App.xaml`, `LuaSTGEditorSharp\MainWindow.xaml`, `LuaSTGEditorSharp\Startup.cs`; UI assets in `LuaSTGEditorSharp\images\` and templates in `LuaSTGEditorSharp\Templates\`; dialogs in `LuaSTGEditorSharp\Windows\`; editor commands/messages under `LuaSTGEditorSharp\EditorData\`.
- `LuaSTGEditorSharp.Core` — core data model and engine: `LuaSTGEditorSharp.Core\EditorData\` (commands, documents/meta, node types), `LuaSTGEditorSharp.Core\Plugin\` (plugin API), `LuaSTGEditorSharp.Core\Lua\LuaSyntax.xml` (syntax highlighting), `LuaSTGEditorSharp.Core\Packer\` (packaging), `LuaSTGEditorSharp.Core\Execution\` (run config), plus shared icons in `LuaSTGEditorSharp.Core\images\`.
- `LuaSTGEditorSharp.Core.Windows` — WPF-specific helpers and windows: `LuaSTGEditorSharp.Core.Windows\Input\*.xaml` (input dialogs), `LuaSTGEditorSharp.Core.Windows\CodePreviewWindow.xaml`, `LuaSTGEditorSharp.Core.Windows\AboutNode.xaml`, selector hooks in `LuaSTGEditorSharp.Core.Windows\InputWindowSelector.cs`.
- `LuaSTGEditorSharp.Core.Cli` — CLI entrypoint for headless/utility workflows: `LuaSTGEditorSharp.Core.Cli\Program.cs`, argument parsing in `ArgsResolver.cs` / `ArgsGrouper.cs`, publish profile in `Properties\PublishProfiles\FolderProfile.pubxml`.
- `LuaSTGLib.Default` — default plugin implementation: `LuaSTGLib.Default\DefaultPluginEntry.cs`, `DefaultExecution.cs`, `DefaultNodeTypeCache.cs`, and WPF view in `DefaultViewDefinition.xaml`.

## Nodes and Plugin Packs
- `LuaSTGNode.Legacy` — large legacy node library: node categories in `LuaSTGNode.Legacy\EditorData\Node\*` (Audio/Boss/Bullet/Laser/etc.), meta definitions in `EditorData\Document\Meta\*.cs`, toolbox wiring in `PluginToolbox.cs`, node config in `NodesConfig.cs`, resource lists in `ResourceList\*.json`, icons in `images\`, and SFX in `se\*.wav`.
- `LuaSTGNode.Legacy.Windows` — WPF input/view layer for legacy nodes: `LuaSTGNode.Legacy.Windows\Input\*.xaml` (typed editors), canvas editors in `Input\Canvas\*`, converters in `Input\Converter\*`, and `ViewDefinition.xaml`.
- `LuaSTGPlusLib` — plugin entry for LuaSTG ex+ 0.83: `LuaSTGPlusLib\PluginEntry.cs`, execution in `LSTGEXPlusExecution.cs`, dependency list in `LuaSTGPlusLib.dependencies`.
- `LuaSTGSubLib` — plugin entry for LuaSTG Sub (beta): `LuaSTGSubLib\PluginEntry.cs`, execution in `LSTGSubExecution.cs`, dependency list in `LuaSTGSubLib.dependencies`.
- `LuaSTGXLib.Legacy` — plugin entry for LuaSTG -x TP v7.0 (experimental): `LuaSTGXLib.Legacy\PluginEntry.cs`, execution in `LSTGXExecution.cs`, dependency list in `LuaSTGXLib.Legacy.dependencies`.

## Utilities and Tests
- `DanmakuRandomizer` — plugin tool UI for random bullet pattern generation: models in `DanmakuRandomizer\Model\*`, view in `DanmakuRandomizer\View\DanmakuRandomizer.xaml`, entry tool in `DanmakuRandomizerPluginTool.cs`.
- `ExtensionRegister` — Windows file association registrar: `ExtensionRegister\Program.cs` writes registry entries for `.lstges`/`.lstgproj`, uses `app.manifest` and `File.ico`.
- `NodeTest` — MSTest-based test project: tests like `NodeAttributeValidationTest.cs`, `NodeParityCheckTest.cs`, helpers in `NodeTestBase.cs`, plus `Imaginary\ImaginaryNode.cs`.
- `.github` — GitHub metadata: issue templates in `.github\ISSUE_TEMPLATE\*.md`, CI build in `.github\workflows\ci.yml`.
- `.git` — local Git metadata (history, refs, config).
