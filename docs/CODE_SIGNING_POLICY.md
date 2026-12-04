# Code Signing Policy

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

## Project

Mercury Survey Programming V2 is a Windows desktop utility for authorized Mercury Analytics Dimensions users. It helps create and copy survey programming project folders from configured GitHub template repositories, manage template configuration, and publish controlled updates.

Access to useful production workflows requires an account on the configured Dimensions server and appropriate GitHub/template permissions. Making the source code public does not grant access to those external systems.

## Signing Scope

The following Windows release artifacts are intended to be signed:

- `Mercury Survey Programming V2.exe`
- `Mercury Survey Programming V2 Setup.exe`
- Supporting release utilities packaged with the installer, such as reset or branch-management utilities

Debug builds, local test builds, and manually edited binaries should not be signed as production releases.

## Public Repository

https://github.com/praneetpant/MercurySurveyProgrammingV2

## Release Source

Production signing should only be requested for artifacts built from the public source repository and a tagged release commit.

Release artifacts should be reproducible from:

- The repository source at the release tag
- The documented build scripts under `Installer\`
- GitHub Actions or another SignPath-trusted build system

## Team Roles

Committers and reviewers:

- Project maintainers with write access to the public repository

Approvers:

- Repository owners or release maintainers responsible for approving SignPath signing requests

Before applying to SignPath, replace these descriptions with links to the actual GitHub organization/team pages or repository collaborators page.

## Privacy

The application stores user configuration under the current Windows user profile and encrypts sensitive local credentials using Windows current-user protection where implemented.

The application connects to configured external services only for user-requested or application-required workflows, including:

- Configured Dimensions servers
- Configured GitHub template/configuration repositories
- The update manifest and release download locations

The application does not intentionally transmit local project contents except when an authorized user explicitly runs template upload/sync features.

## Security Notes

Release packages must not include real tokens, private keys, passwords, or production secrets. Placeholder files may be packaged only when they are empty or contain non-secret sample values.

Installer packages should be scanned before release and submitted to Microsoft Defender as a false positive if they are incorrectly detected.

