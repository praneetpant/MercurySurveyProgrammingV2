# Installer Shared Files

This folder intentionally contains only public-safe placeholder configuration.

Private production files such as encrypted GitHub tokens, source-repo tokens, GitHub App private key material, or encrypted token backups must stay out of git. For a private production build, place the real `repositories.json` and update manifest beside the installer build locally or provide them through secure CI secrets.
