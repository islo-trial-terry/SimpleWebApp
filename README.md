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

## CI

`.github/workflows/ci.yml` runs on pushes to `main` and on pull requests. It runs
`./build.sh all`, then builds the Docker image and smoke-tests `/health`, `/` and `/about`
against a running container. The image is not pushed anywhere.
