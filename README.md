# SimpleWebApp

Simple. Web. App.

A minimal ASP.NET Core app that serves static HTML pages (a home page and an About page) and a health endpoint.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (the version is pinned in `global.json`)
- Bash, to run `build.sh`
- Docker (optional), for the container image

## Build and test

```bash
./build.sh            # same as ./build.sh all: restore, format check, build, test
./build.sh restore    # dotnet restore
./build.sh format     # dotnet format --verify-no-changes
./build.sh build      # dotnet build -c Release --no-restore
./build.sh test       # dotnet test -c Release --no-build (results go to TestResults/)
./build.sh pages      # dotnet publish, then stage the static site (wwwroot) in artifacts/pages/
./build.sh new-page <route> <title>   # add a page from the shared layout (see "Pages and styling")
```

`build` and `test` need an earlier `restore` (and `test` needs a `build`). The build treats
warnings as errors and enforces the code style rules in `.editorconfig`. Run `dotnet format`
to fix formatting problems.

## Run locally

```bash
dotnet run --project src/SimpleWebApp
```

The app listens on http://localhost:5000 (see `src/SimpleWebApp/Properties/launchSettings.json`).

## Docker

```bash
./build.sh docker                                  # docker build -t simplewebapp .
docker run --rm -p 8080:8080 simplewebapp
curl http://localhost:8080/health
```

The container listens on port 8080 and runs as the non-root `app` user.

## Endpoints

| Path      | Description                                                             |
| --------- | ----------------------------------------------------------------------- |
| `/`       | Static HTML page (`src/SimpleWebApp/wwwroot/index.html`)                |
| `/about`  | About page, placeholder content (`src/SimpleWebApp/wwwroot/about.html`) |
| `/health` | Health check. Returns `200 Healthy`.                                    |

Every page in `wwwroot` is served at its extensionless URL (`wwwroot/docs/intro.html` at
`/docs/intro`), on Kestrel and on GitHub Pages alike. A trailing slash (`/about/`) returns
404 on both.

## Pages and styling

All pages share one layout and one stylesheet:

- `templates/page.html` is the page layout: the `<head>` (viewport and stylesheet link), the
  header with the brand and the Home and About links, an empty `<main class="container">`, and
  the footer.
- `src/SimpleWebApp/wwwroot/css/site.css` holds all of the styling (plain CSS, no external
  fonts or frameworks, light and dark mode through `prefers-color-scheme`). Pages have no
  `<style>` blocks or `style="…"` attributes, so changing `site.css` restyles every page.

To add a page, scaffold it from the layout and then fill in its `<main>`:

```bash
./build.sh new-page contact "Contact"                       # wwwroot/contact.html at /contact
./build.sh new-page docs/getting-started "Getting started"  # nested pages work too
```

`new-page` writes the stylesheet and nav links as relative paths with the right number of
`../` for the page's folder depth, so the page works at `/` locally and under `/SimpleWebApp/`
on GitHub Pages. Do not write root-absolute paths like `href="/css/site.css"`. To add a link
to the nav, change `templates/page.html` and the header of every existing page together.

The tests in `tests/SimpleWebApp.SmokeTests/SiteLayoutTests.cs` find every
`wwwroot/**/*.html` page on disk. Each page must match the layout's header and footer, link
only `site.css`, have the stylesheet resolve from its own URL (locally and under
`/SimpleWebApp/`), have working nav links, have no inline styles, and return 404 with a
trailing slash. A page added without the layout fails the build.

## CI

`.github/workflows/ci.yml` runs on pushes to `main` and on pull requests. It runs
`./build.sh all`, scaffolds a throwaway nested page with `./build.sh new-page` and reruns the
tests against it, then builds the Docker image and smoke-tests `/health`, `/`, `/about` and
`/css/site.css` against a running container. It also runs `scripts/check_site.py` there, which
requests every `wwwroot` page and checks that its stylesheet and nav links resolve. The image
is not pushed anywhere.

## Deployment

`.github/workflows/deploy-pages.yml` ("Deploy to GitHub Pages") deploys the app to GitHub
Pages on every push to any branch, including `main`. It can also be run by hand on a chosen
branch with **Run workflow** (`workflow_dispatch`). Tag pushes do not deploy.

Site URL: https://islo-trial-terry.github.io/SimpleWebApp/

A repository has only one Pages site, so every deploy replaces it. The site shows the branch
that deployed most recently, not necessarily `main`. Push to `main` (or run the workflow on
`main`) to put `main` back. Deploys queue one at a time and are never cancelled midway.

The workflow runs `./build.sh all`, stages the site with `./build.sh pages`, and deploys
`artifacts/pages/` with the official Pages actions. It then checks that `/`, `/about`,
`/css/site.css` and `/images/about-placeholder.svg` on the public URL return HTTP 200, retrying for about two
minutes to allow for publication delay. It then runs `scripts/check_site.py` against the
public URL, which checks every `wwwroot` page in the same way. The run fails if any check fails.

GitHub Pages only hosts static files, so only the static pages in `wwwroot` are deployed.
`/health` exists only when the app runs under Kestrel (`dotnet run`) or Docker. The pages use
relative links so they work both at `/` locally and under `/SimpleWebApp/` on Pages.

One-time setup (needs a repository admin): Settings → Pages → Build and deployment →
Source: **GitHub Actions**. Pages on a private repository needs a paid GitHub plan, and the
site must be publicly visible for the URL check to pass.

By default the `github-pages` environment only accepts deployments from `main`, and deploys
from other branches fail at the deploy job. To let any branch deploy, a repository admin
must change Settings → Environments → `github-pages` → Deployment branches and tags to
**No restriction**, or add the branches that may deploy.
