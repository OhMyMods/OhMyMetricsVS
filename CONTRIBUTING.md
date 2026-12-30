# Contributing to OhMyMetrics

Thank you for your interest in OhMyMetrics. This guide explains how to report problems, propose changes and get a pull request merged.

## Ways to contribute

- **Report a bug.** Use the [bug report form](https://github.com/OhMyMods/OhMyMetricsVS/issues/new/choose). The mod version, the game version and the lines the mod wrote to the server log make a report much easier to act on.
- **Propose a metric or a feature.** Use the [feature request form](https://github.com/OhMyMods/OhMyMetricsVS/issues/new/choose) and describe the question you want to answer about your server. That matters more than the exact metric you have in mind.
- **Ask a question.** Questions about installing, configuring or using the mod go to the [discussions](https://github.com/OhMyMods/OhMyMetricsVS/discussions), not to the issues.
- **Send a pull request.** Small fixes can go straight to a pull request. For anything larger, please open an issue first so we can agree on the approach before you invest time.

## Development setup

You need two things:

- the **.NET 10 SDK**
- the files of a **Vintage Story dedicated server**, version 1.22.0 or newer

### With Nix

The repository contains a Nix flake that provides both. Run `nix develop`, or allow the included `.envrc` if you use direnv.

### Without Nix

Install the .NET 10 SDK and point the `VINTAGE_STORY` environment variable at the folder that contains the game's files (the one with `VintagestoryAPI.dll`):

```sh
export VINTAGE_STORY=/path/to/vintagestory
```

### Building and testing

| Task                          | Command                                                                   |
| ----------------------------- | ------------------------------------------------------------------------- |
| Install packages and tools    | `dotnet restore --locked-mode` and `dotnet tool restore`                  |
| Build                         | `dotnet build`                                                            |
| Unit tests                    | `dotnet test`                                                             |
| Check the formatting          | `dotnet csharpier check .`                                                |
| Build with warnings as errors | `dotnet build --configuration Release --no-incremental --warnaserror`     |
| Build the mod zip             | `dotnet build OhMyMetrics -c Release -t:PackageMod`                       |
| Integration tests             | `dotnet test tests/OhMyMetrics.IntegrationTests -p:IntegrationTests=true` |

The zip is written to `OhMyMetrics/bin/Release/`.

The integration tests start real dedicated servers with the zip installed, so build the zip first. They take about a minute. Plain `dotnet test` skips them.

## Project layout

| Path                                  | Content                                                                 |
| ------------------------------------- | ----------------------------------------------------------------------- |
| `OhMyMetrics.Core`                    | Settings, metrics and exporters. Does not depend on the game.           |
| `OhMyMetrics`                         | The mod itself: reads values from the game and feeds them to the core.  |
| `tests/OhMyMetrics.Core.Tests`        | Unit tests for the core                                                 |
| `tests/OhMyMetrics.Tests`             | Unit tests for the mod                                                  |
| `tests/OhMyMetrics.IntegrationTests`  | Tests that run the packaged mod on a real dedicated server              |
| `packaging`                           | Generates the third-party notices that go into the zip                  |

## What a change needs

- **Tests.** New behaviour comes with tests, and a bug fix comes with a test that fails without the fix. Tests must not depend on each other or on the order they run in. A new setting also needs an integration test that changes it through `/ohmymetrics reload`.
- **Formatting.** The code is formatted with [CSharpier](https://csharpier.com/). Run `dotnet csharpier format .` before you commit.
- **No warnings.** The build treats warnings as errors.
- **No secrets in logs.** Error messages must never contain header values or values that came from environment variables.

Every pull request runs these checks: build, unit tests, integration tests on the oldest supported and on the newest stable game version, formatting, and the build with warnings as errors.

## Pull requests and commit messages

Pull request titles follow [Conventional Commits](https://www.conventionalcommits.org/):

```
<type>(<scope>): <description>
```

For example:

```
feat(metrics): add a metric for the temporal storm state
fix(prometheus): answer scrapes during the autosave
```

The title becomes the entry in the changelog, so write it for someone who runs a server, not for someone who reads the code.

| Type                                               | Use it for                       | Appears in the changelog |
| -------------------------------------------------- | -------------------------------- | ------------------------ |
| `feat`                                             | A new feature, metric or setting | Yes                      |
| `fix`                                              | A bug fix                        | Yes                      |
| `docs`, `test`, `refactor`, `chore`, `ci`, `build` | Everything else                  | No                       |

The scopes in use are `metrics`, `prometheus`, `opentelemetry`, `settings` and `packaging`. The scope is optional.

A change that breaks existing setups (renamed setting, renamed metric, changed default) gets an exclamation mark after the type or scope, as in `feat(settings)!: rename ...`, and a line in the description that says what users have to change.

## Versions and releases

Releases are automated. The version number and `CHANGELOG.md` are generated from the pull request titles, so please do not edit `CHANGELOG.md` or the version in `OhMyMetrics/modinfo.json` by hand.

## Dependencies

Dependency updates are opened automatically once a week, so there is no need to send them by hand. Two things to know if your change touches dependencies:

- The OpenTelemetry packages stay on 1.20.x on purpose. Newer versions need a newer `System.Diagnostics.DiagnosticSource` than the game's .NET runtime provides, and with them the metrics of other mods and libraries are no longer exported.
- All libraries are merged into the mod's DLL and shipped to every user. A new dependency should be widely used and well maintained. The package step fails until the text of its license is present in `packaging/licenses/`.

## License

By contributing you agree that your contribution is released under the [MIT License](LICENSE).
