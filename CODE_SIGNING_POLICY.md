# Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by
[SignPath Foundation](https://signpath.org/).

**Status:** the project is applying to the SignPath Foundation open-source programme.
Until it is accepted and configured, releases are published **unsigned** and their release
notes say so. Signed releases are announced in the release notes.

## What is signed

* The Windows installer `clawPDF_<version>_setup.msi` attached to
  [GitHub releases](https://github.com/jessehaemmerle/clawPDF/releases).
* Only files built from the source code in this repository are signed. Third-party
  binaries included in the installer (see [docs/THIRD-PARTY.md](docs/THIRD-PARTY.md)) are
  never signed with this project's certificate.

## How releases are built

* Releases are built exclusively by the GitHub Actions workflow
  [`.github/workflows/build.yml`](.github/workflows/build.yml) on GitHub-hosted runners,
  from a commit on the `main` branch of the public repository
  [jessehaemmerle/clawPDF](https://github.com/jessehaemmerle/clawPDF).
* Every build installs the MSI on a clean Windows runner (install, create printer, test print,
  uninstall) before a release can be published.
* The unsigned installer is passed to SignPath as a GitHub Actions artifact, so SignPath can
  verify that it was built by this workflow from this repository.
* `SHA256SUMS.txt` is generated after signing and attached to every release.

## Team roles

| Role | Members |
|------|---------|
| Committers and reviewers | [@jessehaemmerle](https://github.com/jessehaemmerle) |
| Approvers (approve each signing request) | [@jessehaemmerle](https://github.com/jessehaemmerle) |

* All members use multi-factor authentication for GitHub and SignPath.
* Every signing request is approved manually in SignPath by an approver.
* Changes from outside contributors are only merged after review via pull request.

## Privacy

clawPDF does not transfer any data unless the user configures it. See the
[privacy policy](PRIVACY.md). The installer shows this information before installation.

## Verify a download

```powershell
Get-FileHash .\clawPDF_0.9.5_setup.msi -Algorithm SHA256        # compare with SHA256SUMS.txt
Get-AuthenticodeSignature .\clawPDF_0.9.5_setup.msi | Format-List  # signed releases
```

A valid signature shows the signer `SignPath Foundation`. Windows SmartScreen builds
reputation for new files over time, so a warning can still appear for a new release
even when it is signed.
