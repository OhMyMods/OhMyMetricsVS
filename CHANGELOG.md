# Changelog

## [0.1.1](https://github.com/OhMyMods/OhMyMetricsVS/compare/v0.1.0...v0.1.1) (2026-12-30)


### Bug Fixes

* add project logo and icon ([#4](https://github.com/OhMyMods/OhMyMetricsVS/issues/4)) ([a8584c4](https://github.com/OhMyMods/OhMyMetricsVS/commit/a8584c4d6f03009feab47718a3873fec9bafe2ee))

## 0.1.0 (2026-12-30)


### Features

* export server metrics to Prometheus and OpenTelemetry ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **metrics:** add network traffic by transport and direction ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **metrics:** add optional per-code detail for entity and block entity metrics ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **metrics:** add player metrics for count, limit, joins, deaths and ping ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **metrics:** add server metrics for tick duration and budget, uptime, pauses, log entries, and the memory and error limits ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **metrics:** add world metrics for chunks, entities, block entities, block changes and saves ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **metrics:** export .NET runtime metrics, and metrics of other mods and libraries once their namespace is listed ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **metrics:** filter metrics per namespace with include and exclude patterns ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **opentelemetry:** push over gRPC or HTTP with custom headers, timeout, gzip compression, cumulative or delta temporality and a configurable interval ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **packaging:** ship as a single DLL with all dependencies merged, so it does not conflict with the libraries of other mods ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **prometheus:** serve a scrape endpoint with configurable host, port and path, optional UTF-8 names, unit suffixes and resource labels ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **settings:** apply changed settings without a restart through `/ohmymetrics reload` ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **settings:** identify the server by service name, instance name and custom labels ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
* **settings:** write a settings file with defaults on first start, with environment variable overrides and `${VAR}` interpolation ([1079c47](https://github.com/OhMyMods/OhMyMetricsVS/commit/1079c47046331f50d01d9acc2fba6e3d90fa5398))
