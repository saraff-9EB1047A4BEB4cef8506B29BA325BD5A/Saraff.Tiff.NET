# Publishing to nuget.org

Publishing uses [NuGet Trusted Publishing](https://www.nuget.org/account/trustedpublishing)
with GitHub Actions OIDC. No long-lived `NUGET_API_KEY` secret is required.

## One-time nuget.org setup

1. Sign in to <https://www.nuget.org/account/trustedpublishing>.
2. Add a trusted publishing policy:
   - **Repository Owner:** `saraff-9EB1047A4BEB4cef8506B29BA325BD5A`
   - **Repository:** `Saraff.Tiff.NET`
   - **Workflow File:** `publish.yml` (file name only, not the full path)
   - **Environment:** `nuget`
   - **Scopes:** allow pushing new packages and new versions for the
     `Saraff.Tiff` package.
3. Choose the individual account or organization that owns `Saraff.Tiff` as
   the policy owner.

## One-time GitHub setup

1. Create an environment named `nuget` in the repository settings
   (`Settings -> Environments`). Required reviewers are recommended for release
   protection.
2. Add a repository secret named `NUGET_USER` containing the nuget.org profile
   name (not the email address). For this repository the value is `SARAFF`.

The workflow does not need any API key secret.

## Publishing a release

1. Create a GitHub Release with a tag such as `v2.0.1`.
2. Publishing the release starts `.github/workflows/publish.yml`.
3. The workflow builds, tests, packs `Saraff.Tiff` with the release version,
   requests a short-lived API key through OIDC, and pushes both the `.nupkg` and
   `.snupkg` files.

The same workflow can be started manually from the Actions tab
(`workflow_dispatch`) by providing a version such as `2.0.1`.

The temporary nuget.org API key is valid for one hour and is requested
immediately before the push steps.

## Version consistency

The package version comes from the release tag (or the manual version input).
`AssemblyVersion` and `FileVersion` are derived from the numeric part by the
SDK, so package `2.0.1` produces assembly/file version `2.0.1.0`.

The workflow runs `eng/verify-version.ps1` before publishing. The script checks:

- the version written to the `.nuspec` inside the `.nupkg`;
- `AssemblyVersion` of `Saraff.Tiff.dll` for every built target framework;
- `FileVersion` of the same assemblies.

The same verification runs in the CI pack job.
