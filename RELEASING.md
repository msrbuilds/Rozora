# Releasing Rozora

The public updater reads the latest stable release of [msrbuilds/Rozora](https://github.com/msrbuilds/Rozora). Use the project folder containing build.cmd as the repository root. Keep personal settings, .remember, build outputs and local logs out of Git.

1. Install the Windows 11 SDK and .NET Framework 4.8 on the Windows build machine. The compiler and Windows.winmd are discovered by build.cmd.
2. Set AssemblyVersion in Updates.cs to the next version with a zero fourth component. For 1.0.0 the value is 1.0.0.0.
3. From PowerShell run `./release.ps1 -Tag v1.0.0` using the matching tag. It compiles, packages and runs the isolated verification suite. Inspect the three wizard renders under dist. Do not distribute Verify.exe or the bare development executable.
4. After reviewing the commit, push its matching version tag. GitHub Actions builds and verifies it, then creates a draft with the ZIP and SHA-256 checksum. Review the notes and assets before publishing as the latest stable release. Manual workflow runs build artifacts without publishing.
5. For a manual release attach exactly `Rozora-win-x64.zip` and `Rozora-win-x64.zip.sha256` from dist. Keep those names stable. The installer requires GitHub's sha256 digest for the ZIP. Check an earlier version against the public release using **Check for updates**.

The distribution is portable and unsigned. The digest verifies consistency with GitHub's release metadata. Protect repository write access and release tags. If you add Windows code signing, sign the executable before generating the ZIP and rerun verification.

## Recovery

When installing, Rozora stages the verified files in a private subfolder of the app directory. File-copy failure triggers restoration of the old files. After a successful restart the app removes the staging folder and backup. If Windows blocks a replacement, exit Rozora and extract a known good release into a writable folder. Preferences remain in the user's LocalAppData folder.

## Forks

Change Repo in Updates.cs and the repository check in the workflow before distributing a fork. Otherwise it will look for updates from msrbuilds/Rozora.
