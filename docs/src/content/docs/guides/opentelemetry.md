---
title: OpenTelemetry
description: Push OhMyMetrics metrics to an OpenTelemetry collector or a hosted backend over OTLP.
sidebar:
  order: 3
---

The OpenTelemetry exporter pushes the metrics over OTLP, to a collector or directly to a backend that accepts OTLP. It is off by default and can run next to the Prometheus exporter.

## Send to a collector

Turn the exporter on and give it the address of the collector:

```json
"OpenTelemetry": {
  "Enabled": true,
  "Endpoint": "http://collector:4317"
}
```

The same with environment variables:

```sh
OHMYMETRICS_OPENTELEMETRY_ENABLED=true
OHMYMETRICS_OPENTELEMETRY_ENDPOINT=http://collector:4317
```

Without an endpoint the exporter sends to `localhost`. A collector needs an OTLP receiver to take the data. This minimal configuration prints everything it receives, which is handy for a first test:

```yaml title="collector.yaml"
receivers:
  otlp:
    protocols:
      grpc:
        endpoint: 0.0.0.0:4317
      http:
        endpoint: 0.0.0.0:4318

exporters:
  debug:
    verbosity: detailed

service:
  pipelines:
    metrics:
      receivers: [otlp]
      exporters: [debug]
```

## Choose the protocol

| [`Protocol`](../../reference/settings/#opentelemetry) | Usual port | Endpoint |
| --- | --- | --- |
| `Grpc` (default) | 4317 | `http://collector:4317` |
| `HttpProtobuf` | 4318 | `http://collector:4318` |

With `HttpProtobuf` the mod adds `/v1/metrics` to an endpoint that has no path. If your backend uses a different path, write the complete URL, for example `https://otlp.example.com/otlp/v1/metrics`.

## Authenticate

Hosted backends usually expect a token in a header. Keep the token in an environment variable and refer to it from the settings file, so that it never sits in the file itself:

```json
"OpenTelemetry": {
  "Enabled": true,
  "Protocol": "HttpProtobuf",
  "Endpoint": "https://otlp.example.com/v1/metrics",
  "Headers": { "Authorization": "Bearer ${OTLP_TOKEN}" }
}
```

The standard `OTEL_EXPORTER_OTLP_HEADERS` variable works as well and replaces the headers from the file.

## TLS and certificates

An `https://` endpoint with a certificate from a public certificate authority needs no setup.

For anything else there are three environment variables, each holding the path of a PEM file. They have no counterpart in the settings file.

| Variable | File |
| --- | --- |
| `OTEL_EXPORTER_OTLP_CERTIFICATE` | Certificate of a private certificate authority that signed the collector's certificate |
| `OTEL_EXPORTER_OTLP_CLIENT_CERTIFICATE` | Client certificate, if the collector asks for one |
| `OTEL_EXPORTER_OTLP_CLIENT_KEY` | Private key of the client certificate |

:::note[An error at startup that you can ignore]
With a private certificate authority the exporter logs this once when it starts, although the export works:

```text wrap
CA Certificate chain validation failed for certificate 'CN=Example CA'. Errors: UntrustedRoot: The certificate was not trusted.
```
:::

## Check that data arrives

A successful export is silent. A failed one is logged as an error in the server log, followed by a stack trace:

```text wrap
Exporter-OpenTelemetryProtocol: Exporter failed send data to collector to http://localhost:4318/v1/metrics endpoint. Data will not be sent. Exception: System.Net.Http.HttpRequestException: Connection refused (localhost:4318)
```

| The message contains | Likely cause |
| --- | --- |
| `Connection refused` | Nothing is listening at the endpoint: wrong host or port, or the collector is down. |
| `The remote certificate is invalid` | The collector's certificate comes from an authority the server doesn't know. See [TLS and certificates](#tls-and-certificates). |
| `HTTP/2 error code 'PROTOCOL_ERROR'` | `Grpc` is talking to an HTTP endpoint. Change the protocol or the port. |

To see the successful exports too, set [`LogLevel`](../../reference/settings/#loglevel) to `Info`.

## What the backend receives

Every export describes the server through [resource attributes](../../reference/metrics/#resource-attributes). `service.name` is `vintagestory` and `service.instance.id` is your [`ServerInfo.Name`](../../reference/settings/#serverinfo), which is what tells several servers apart in the backend.

The mod exports every 60 seconds and sends counters as running totals. [`ExportInterval` and `Temporality`](../../reference/settings/#opentelemetry) change that, for backends that want data more often or expect the change since the last export.
