# Mercury Survey Programming V2

Mercury Survey Programming V2 is a Windows desktop utility for Dimensions survey template projects. It helps authenticated users download, configure, and maintain shared template repositories used by the Mercury workflow.

This public source tree is prepared for open-source code-signing review. It intentionally excludes production GitHub tokens, GitHub App private keys, encrypted token backups, release packages, and generated binaries.

## Build

Requirements:

- Windows
- Visual Studio or Build Tools with MSBuild and .NET Framework 4.8 targeting pack

Build the application:

```powershell
msbuild "Mercury Survey Programming.sln" /restore /p:Configuration=Release /p:Platform="Any CPU"
```

Build the installer after the release build:

```powershell
.\Installer\build-installer.ps1
```

The public installer build does not bundle Microsoft's .NET Framework 4.8 redistributable. Private release builds may place `Installer\Redist\NDP48-x86-x64-AllOS-ENU.exe` before packaging when an offline bootstrapper is required.

## Configuration

Public placeholders live in `Mercury Survey Programming\repositories.json` and `Installer\Shared\repositories.json`. Production builds should provide real repository configuration through private local files or secure CI secrets, never through committed source.

## Signing

Windows releases are intended to be Authenticode-signed through SignPath Foundation once the project is accepted into the open-source program.

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

See `docs\CODE_SIGNING_POLICY.md` and `docs\SIGNPATH_APPLICATION.md`.

## License

MIT. See `LICENSE`.
