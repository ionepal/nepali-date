# Publishing the ionepal Nepali Date libraries

## One-time setup (done by the owner; Claude never handles these accounts or tokens)

Use one company email for all accounts, turn on two-factor sign-in everywhere, and put every token only
into GitHub: repository **Settings → Secrets and variables → Actions → New repository secret**.

| # | Where | What to do | Secret name(s) |
|---|---|---|---|
| 1 | github.com | Create the organisation **ionepal**, a public repository **nepali-date** (this `libraries` folder is its root), and an empty public repository **nepali-date-php**. | — |
| 2 | npmjs.com | Create the organisation **ionepal**; create an automation access token for it. | `NPM_TOKEN` |
| 3 | nuget.org | Sign in, reserve the ID prefix **IoNepal** (gives the verified tick), create an API key for `IoNepal.*` with push rights. | `NUGET_API_KEY` |
| 4 | central.sonatype.com | Register, add the namespace **com.ionepal**, prove it with the DNS TXT record it shows (Cloudflare → ionepal.com → DNS), generate a user token. Create a GPG key for signing and publish its public key to keyserver.ubuntu.com. | `MAVEN_CENTRAL_USERNAME`, `MAVEN_CENTRAL_TOKEN`, `MAVEN_SIGNING_KEY` (ASCII-armoured private key), `MAVEN_SIGNING_PASSWORD` |
| 5 | pub.dev | Sign in with a Google account; create the verified publisher **ionepal.com** (verified through Google Search Console, which already has ionepal.com). Publish 1.0.0 once by hand (`dart pub publish` in `dart/`), then in the package's Admin tab enable automated publishing from GitHub Actions for repository `ionepal/nepali-date`, tag pattern `v{{version}}`. | — (OIDC) |
| 6 | pypi.org | Register; add a "pending trusted publisher": owner `ionepal`, repository `nepali-date`, workflow `release.yml`, environment `pypi`, project `ionepal-nepali-date`. In GitHub, create the environment **pypi**. | — (OIDC) |
| 7 | crates.io | Sign in with GitHub; create an API token with publish rights. | `CARGO_REGISTRY_TOKEN` |
| 8 | packagist.org | Sign in with GitHub; submit `https://github.com/ionepal/nepali-date-php` after the first release has filled it. In GitHub, add a deploy key with write access to **nepali-date-php**. | `PHP_MIRROR_DEPLOY_KEY` (the private half) |
| 9 | Go, Swift | Nothing: they install straight from GitHub tags. | — |

Packages per site (the date pickers are published with the same accounts):

| Site | Packages |
|---|---|
| npm | `@ionepal/nepali-date`, `@ionepal/nepali-date-picker`, `@ionepal/ngx-nepali-date-picker` |
| NuGet | `IoNepal.NepaliDate`, `IoNepal.NepaliDate.WinForms`, `IoNepal.NepaliDate.Wpf`, `IoNepal.NepaliDate.Blazor`, `IoNepal.NepaliDate.Maui` |
| Maven Central | `com.ionepal:nepali-date`, `com.ionepal:nepali-date-picker` |
| pub.dev | `ionepal_nepali_date`, `ionepal_nepali_date_picker` |
| PyPI / crates.io / Packagist | `ionepal-nepali-date` / `ionepal-nepali-date` / `ionepal/nepali-date` |
| Swift Package | products `IoNepalNepaliDate`, `IoNepalNepaliDatePicker` |

## Every release

1. Make the change; if the calendar data ever changes, run `node tools/build-libraries.ts` in the Jyotis
   Patro project (it rewrites every language's data file and the conformance vectors).
2. Set the same new version in every package (`node tools/check-versions.mjs 1.1.0` lists them) and add it to
   `CHANGELOG.md`.
3. Push and wait for **CI** to pass on every language.
4. Tag: `git tag v1.1.0 && git push origin v1.1.0`. The **Release** workflow runs CI again and then publishes to
   npm, NuGet, Maven Central, pub.dev, PyPI, crates.io and Packagist, tags `go/v1.1.0`, and attaches the SQL
   scripts to the GitHub release.

Under Surya-Dhruva 1.0 the dates never change, so releases are for fixes and new functions only.
