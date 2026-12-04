# Mercury Survey Programming V2 Rebuild Spec

## Core Principle
Only PC-specific configuration stays on the PC. Shared app data lives on GitHub and is pulled on login.

## Local Files
- Keep `configuration.json` locally for Dimensions server URL, master GitHub repo URL, encrypted/bundled master token, output root, and user login preferences.
- Treat template lists, superuser lists, upload locks, and sync locks as server-side JSON.
- Delete transient local JSON caches on app close.

## Startup Flow
1. Check for app update without freezing UI.
2. Load local configuration.
3. Prompt for required configuration/token if missing.
4. Login to Dimensions.
5. Pull server JSON from GitHub: templates, display names, visibility, superusers, and any shared settings.
6. Populate the Project tab from server data only.

## Template Model
- Use one master GitHub repository.
- `shared-branch` stores shared JSON files.
- Each template lives in its own branch.
- `main` and `shared-branch` are not shown as templates.
- Template branch name is derived from template name and shown read-only.
- Display name is saved once to server JSON and used in Project tab.
- Hidden templates remain in config but do not show to regular users.

## Sync Rules
- Add, rename, delete, show/hide, and display-name edits immediately sync to GitHub before reporting success.
- Closing Manage Templates runs any pending sync before close.
- Cancel/close must not interrupt an active sync.
- Use a shared lock/queue JSON to serialize writes to `repositories.json`.
- After acquiring the lock, re-download latest server JSON, merge the pending local change, then upload.
- Stale same-PC locks should auto-clear quickly; stale remote locks should expire safely.

## Project Creation
- Output root must be the selected Dropbox `Mercury Survey Programming` directory.
- Final output folder is based on Dimensions URL host (`dimensions4`, `dimensions5`, etc.) and current year.
- If project already exists, show an alert and ask whether to create a lettered backup/new folder inside the current project number.
- Rename files and text content using old MDD/template names and number patterns from the selected template.
- Pressing Enter after project name should trigger Create/Copy.
- After success, show confirmation with a close-app option; if app remains open, clear project fields.

## Upload Flow
- Super users can upload template branches.
- Upload supports optional full resync that deletes remote files missing locally.
- Upload creates a shared upload lock so downloads wait.
- Upload comments include username and timestamp at the beginning.
- Clear old upload log before upload.
- Show progress and current operation.
- Show success only after lock removal completes.
- Clear local folder box after upload finishes or template changes.

## Download Flow
- Users download templates through GitHub API only.
- No Git, GitHub Desktop, or external command-line dependency should be required.
- If upload lock exists, block download and tell the user to try again after five minutes.

## Branch Manager Utility
- Separate utility for super users.
- Login required.
- Pull branch list from the master repo.
- Allow branch delete only in the manager utility, not the main app.
- Deleting a branch should also update server `repositories.json` so the main app no longer shows it.

## Reset Utility
- Separate EXE that clears local app residue/config as needed for a fresh run.
- Should not modify server JSON.

## Installer
- Bundle main app, branch manager, reset utility, .NET Framework 4.8 installer, and initial configuration/token bootstrap.
- App appears in Add/Remove Programs and uninstalls cleanly.
- No Git or third-party app dependency.
- Keep update patch as main EXE only where possible, not the full installer.

## Errors
- Wrong Dimensions password shows a wrong-password message.
- Empty GitHub repo allows initial upload.
- Branch missing/empty repo/token failures should be specific and actionable.
- GitHub auth errors should identify whether master token/config token is missing or rejected.
