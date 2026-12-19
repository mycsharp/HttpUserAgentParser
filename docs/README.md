# Building the documentation

The [published documentation](https://mycsharp.github.io/HttpUserAgentParser/) combines
conceptual guides, real-world examples, benchmarks and a searchable API reference for all three NuGet packages.

- Edit [index.md](index.md) for the landing page.
- Edit the Markdown files under `docs/guides/` for the conceptual guides.
- Edit [template/public/main.css](template/public/main.css) for visual styling and theme customization.
- Edit the public C# XML documentation comments under `src/` to update the generated API reference.

## Local preview

Use the SDK in [global.json](../global.json) and PowerShell 7.3 or later. From the repository root run

```powershell
./eng/Build-Documentation.ps1
Set-Location docs
dotnet docfx serve ../artifacts/site --hostname 127.0.0.1 --port 8080
```

Open [the local preview](http://127.0.0.1:8080/). Use HTTP so navigation and search can load their indexes.
The script restores the repository's pinned DocFX tool and reads the .NET 11 Release assemblies
and XML documentation. Pass `-NoBuild` only if those outputs are current.
Generated metadata under `docs/obj` and the website under `artifacts/site` are ignored by Git.

## Publishing

PR validation builds the documentation with warnings treated as errors. A push to `main`
uploads the site when Pages is enabled. The deployment job waits for the build, tests,
package validation and Native AOT matrix to succeed. Only that job receives Pages write
and identity token permissions. The deployment uses the `github-pages` environment.

For a new repository, select **GitHub Actions** under **Settings → Pages → Build and deployment**
before pushing to `main`. The workflow deploys a static artifact directly, so no generated
files need to be committed to a publication branch.
