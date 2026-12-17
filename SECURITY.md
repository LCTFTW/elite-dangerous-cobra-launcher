# Security

## Reporting a vulnerability
Please report security problems privately: on the repository's **Security** tab, choose **Report a vulnerability**. Don't open a public issue for them.

Include what you found, how to reproduce it, and which version and download (Setup, or the standalone or needs-dotnet10 zip) you used. This is a hobby project, so there's no fixed response time, but reports are taken seriously.

## Scope
- In scope: Cobra Launcher itself, for example how it downloads min-ed-launcher, what it writes on disk (settings, sets, the links in the game's `Options` folder), and the release builds.
- Not in scope: min-ed-launcher, which handles the Frontier login and credentials. Report those issues to [min-ed-launcher](https://github.com/rfvgyhn/min-ed-launcher).

## Verifying a download
Each release lists SHA-256 checksums in `SHA256SUMS.txt` and has a build provenance attestation:
```
gh attestation verify <file> --repo LCTFTW/elite-dangerous-cobra-launcher
```
