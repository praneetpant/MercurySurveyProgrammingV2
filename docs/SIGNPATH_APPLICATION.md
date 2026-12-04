# SignPath Foundation Application Notes

Use this as the working checklist for applying to SignPath Foundation's free open-source code-signing program.

## Current Goal

Get Authenticode signatures for Mercury Survey Programming V2 Windows release artifacts so users see a verified publisher and antivirus/SmartScreen systems have a stronger trust signal.

Signing does not guarantee zero antivirus detections. Antivirus tools may still flag suspicious behavior, packaging, download reputation, or rarely-seen binaries. Signing is still the right baseline for public Windows distribution.

## Project Summary

Mercury Survey Programming V2 is a Windows Forms desktop app for authorized Dimensions users. It creates/copies survey programming projects from GitHub template repositories, manages local configuration, supports controlled template administration, and self-updates from published release artifacts.

Production use requires a valid account on the configured Dimensions server and appropriate template repository access. Public source availability does not grant those credentials.

## Eligibility Checklist

- [x] Public source repository exists: https://github.com/praneetpant/MercurySurveyProgrammingV2
- [x] Repository contains an OSI-approved open-source license: MIT.
- [x] README links to `docs/CODE_SIGNING_POLICY.md`.
- [ ] Download/release page links to the code signing policy.
- [ ] Project has already released the Windows installer format that should be signed.
- [ ] Release artifacts do not include real secrets.
- [ ] Maintainers use MFA on GitHub and SignPath accounts.
- [ ] Team roles are documented in `docs/CODE_SIGNING_POLICY.md`.
- [ ] CI build produces the installer artifact from a tagged release.

## License Decision

SignPath Foundation requires an OSI-approved open-source license and no proprietary non-open-source components in the signed package.

Recommended simple license for permissive release: MIT.

The public source tree currently uses the MIT License.

## Artifacts To Sign

- `Mercury Survey Programming V2.exe`
- `Mercury Survey Programming V2 Setup.exe`
- `Mercury Survey Branch Manager.exe`
- `Mercury Survey Programming V2 Reset.exe`

## Current Local Build Commands

Build release app:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' 'D:\Codex\R&D\DownloadV2\Mercury Survey Programming.sln' /restore /p:Configuration=Release /p:Platform='Any CPU'
```

Build installer:

```powershell
& 'D:\Codex\R&D\DownloadV2\Installer\build-installer.ps1'
```

## Recommended Next Technical Step

Move the release build into GitHub Actions so SignPath can verify origin and sign artifacts from the public repository. The current local scripts can remain the source of truth, but the release workflow should run them on a trusted CI runner.

## Antivirus Follow-Up

For each release:

- Scan the built installer.
- Submit false positives to Microsoft Defender Security Intelligence.
- Avoid installer packers or bootstrapper patterns that resemble malware behavior where possible.
- Prefer a standard installer tool such as WiX Toolset or Inno Setup over IExpress for future releases.

