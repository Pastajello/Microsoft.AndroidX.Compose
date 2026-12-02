# Releasing

Packages: `Pastajello.AndroidX.Compose`, `Pastajello.AndroidX.Compose.Maui`,
`Pastajello.AndroidX.Compose.Maui.Expressive` and
`Pastajello.AndroidX.Compose.Templates`, all with the same version, published
only to GitHub Packages (`https://nuget.pkg.github.com/Pastajello/index.json`)
by [`.github/workflows/build.yml`](../.github/workflows/build.yml).

## Versions

| Build | Version | Published |
|---|---|---|
| Pull request | `<prefix>-beta.<run>` | no (artifacts only) |
| Push to `main` | `<prefix>-beta.<run>` | GitHub Packages |
| Tag `v<prefix>` | `<prefix>` | GitHub Packages + GitHub Release |
| Tag `v<prefix>-<label>` | `<prefix>-<label>` | GitHub Packages + GitHub Release (prerelease) |

`<prefix>` is `ComposePackageVersionPrefix` in
[`eng/Versions.props`](../eng/Versions.props). A tag whose `X.Y.Z` doesn't match
it fails the build, so a release can't go out with a version the `main` builds
don't lead up to. Pre-1.0, a minor version may contain breaking changes.

## Steps

1. Make sure `main` is green.
2. Move public API entries from `PublicAPI.Unshipped*.txt` to
   `PublicAPI.Shipped*.txt` in `src/Microsoft.AndroidX.Compose`,
   `src/Microsoft.AndroidX.Compose.Maui` and
   `src/Microsoft.AndroidX.Compose.Maui.Expressive` (keep the `#nullable enable`
   header in both files).
3. In [`CHANGELOG.md`](../CHANGELOG.md), rename `## [Unreleased]` to
   `## [X.Y.Z] - YYYY-MM-DD` and add a new empty `## [Unreleased]` above it.
4. Check `ComposePackageVersionPrefix` in `eng/Versions.props` is `X.Y.Z`.
5. Commit, push, and tag the commit:

   ```bash
   git tag vX.Y.Z
   git push origin vX.Y.Z
   ```

   For a preview, tag `vX.Y.Z-preview.1` (and use `## [X.Y.Z-preview.1]` in the
   changelog).
6. The tag build publishes the packages and the `release` job creates the
   GitHub Release with the changelog section as notes and the `.nupkg` files
   attached.
7. Bump `ComposePackageVersionPrefix` to the next version (for example
   `X.Y+1.0`) so later `main` builds (`X.Y+1.0-beta.<run>`) sort after the
   release.

## Checking a release locally

```bash
scripts/release-notes.sh X.Y.Z
```

```bash
dotnet pack src/Microsoft.AndroidX.Compose.Maui.Expressive -c Release -o artifacts -p:PackageVersion=X.Y.Z
```

The package README for each library is in `eng/package-readme/`; IDs,
authors, license and repository metadata are in `Directory.Build.props`.
