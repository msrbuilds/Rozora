# Releasing Rozora

The public updater reads the latest stable release of [msrbuilds/Rozora](https://github.com/msrbuilds/Rozora). Use the project folder containing build.cmd as the repository root. Keep personal settings, .remember, build outputs and local logs out of Git.

1. Install the Windows 11 SDK and .NET Framework 4.8 on the Windows build machine. The compiler and Windows.winmd are discovered by build.cmd.
2. Set AssemblyVersion in Updates.cs to the next version with a zero fourth component. For 1.0.0 the value is 1.0.0.0.
3. From PowerShell run `./release.ps1 -Tag v1.0.0` using the matching tag. It compiles, packages and runs the isolated verification suite. Inspect the three wizard renders under dist. Do not distribute Verify.exe or the bare development executable.
4. Push a matching version tag only after reviewing the commit. Pull requests and manual runs produce verification artifacts only. With the repository variable `SIGNPATH_ENABLED` set to `false`, a verified version tag creates an unsigned draft with the ZIP, checksum and a SmartScreen notice.
5. With signing enabled, approve the request in SignPath after reviewing the repository, workflow, tag, commit and file. The workflow waits up to one hour. A rejection, timeout or invalid signature stops the release. Resolve the cause before rerunning.
6. Review the GitHub draft and its notes. Verify the ZIP checksum. For signed releases, check the Digital Signatures tab of the extracted executable. Publish manually after review. Keep the names `Rozora-win-x64.zip` and `Rozora-win-x64.zip.sha256` for the updater. Check a previous installation against the public release using **Check for updates**.

## SignPath setup after Foundation approval

Signing is disabled while approval is pending. Leave v1.0.0 and v1.1.0 unchanged. Choose a new version for the first signed release so existing users get the update. Only `rozora.exe` receives an Authenticode signature. The ZIP digest covers the entire package, including the unsigned helpers.

1. In SignPath, link the project to the [GitHub.com trusted build system](https://docs.signpath.io/trusted-build-systems/github). Follow the Foundation instructions for its GitHub App. Limit allowed origins to msrbuilds/Rozora, the release workflow and reviewed version tags. Configure manual approval by @wpacademy and use a submitter-only API token. Enable MFA on both services.
2. Use this [artifact configuration](https://docs.signpath.io/artifact-configuration/examples) as the project default. GitHub wraps the single executable in a ZIP. Confirm the release policy uses the public Foundation certificate and timestamping.

```xml
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file path="rozora.exe">
      <authenticode-sign/>
    </pe-file>
  </zip-file>
</artifact-configuration>
```

3. Protect version tags against unauthorized creation and changes. In GitHub Settings → Environments, create `signpath` with a deployment rule allowing only tags matching `v*`. Store these values there. Keep the token out of the repository and regular Actions variables.

| Environment setting | Type | Value |
| --- | --- | --- |
| SIGNPATH_API_TOKEN | Secret | SignPath submitter token |
| SIGNPATH_ORGANIZATION_ID | Variable | Assigned organization ID |
| SIGNPATH_PROJECT_SLUG | Variable | Assigned project slug |
| SIGNPATH_SIGNING_POLICY_SLUG | Variable | Approved release policy slug |

4. Confirm the expected Windows publisher name is exactly `SignPath Foundation`. Update the public policy, README and website to reflect approval and identify which versions are signed. Set the **repository** Actions variable `SIGNPATH_ENABLED` to `true` last. An environment variable cannot enable the job because its condition runs before environment access.
5. Run a manual verification build before tagging. It tests rejection of unsigned input without contacting SignPath. With signing enabled, the signed build is packaged without recompiling the executable. The script verifies trust, publisher, timestamp, version and archived bytes, generates a fresh checksum and reruns the updater tests. Only the signing job’s output artifact ID goes to the draft job.

Set `SIGNPATH_ENABLED` to `false` for unsigned drafts. Remove the variable to pause both signing and drafting. A missing or invalid value never authorizes an unsigned draft. Cancel any active signing requests separately. If the token was exposed, revoke it in SignPath before replacing the GitHub secret.

## Recovery

When installing, Rozora stages the verified files in a private subfolder of the app directory. File-copy failure triggers restoration of the old files. After a successful restart the app removes the staging folder and backup. If Windows blocks a replacement, exit Rozora and extract a known good release into a writable folder. Preferences remain in the user's LocalAppData folder.

## Forks

Change Repo in Updates.cs and the repository check in the workflow before distributing a fork. Otherwise it will look for updates from msrbuilds/Rozora.
