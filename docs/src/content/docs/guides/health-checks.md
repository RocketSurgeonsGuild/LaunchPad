---
title: Health checks
description: Map the health report, liveness and readiness endpoints with one call, and serve them on a port of their own.
---

`Rocket.Surgery.LaunchPad.AspNetCore` maps the health check endpoints an ASP.NET Core application needs, and can serve them on a port
the application's own endpoints are not on. Its `HealthChecksJoint` registers the health check services (`AddHealthChecks`) and the
endpoints' options, so an application only maps them:

```csharp
using Rocket.Surgery.LaunchPad.AspNetCore;

var app = await WebApplication.CreateBuilder(args).ConfigureDovetail();
app.MapLaunchPadHealthChecks();
await app.RunAsync();
```

## The endpoints

| Path            | Runs               | Answers                                                              |
| --------------- | ------------------ | -------------------------------------------------------------------- |
| `/health`       | every health check | the report as JSON, in the shape the HealthChecks.UI dashboard reads |
| `/health/live`  | no health check    | `Healthy` as long as the application answers                         |
| `/health/ready` | every health check | their overall status as plain text                                   |

Each answers 200 when the status is `Healthy` or `Degraded`, and 503 when it is `Unhealthy`. Every endpoint allows anonymous requests,
even under a fallback authorization policy. `MapLaunchPadHealthChecks` returns a builder for all three, so
`app.MapLaunchPadHealthChecks().RequireAuthorization("ops")` secures them all.

Add the checks themselves with `AddHealthChecks()`, in the host's services or in a [Joint](../writing-a-joint/):

```csharp
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
```

Readiness runs every registered check, so a check needs no tag to keep a pod out of rotation while a dependency is down. Liveness runs
none, so a failing dependency never gets a pod restarted.

An application that sends events through an outbox has [a check of it](../../concepts/events/#the-health-check-of-an-outbox) already, which
reports `Degraded` when events don't get away.

### The health report

`/health` is written by `LaunchPadHealthCheckResponseWriter`, which writes the report with a `Utf8JsonWriter`, never through reflection
([JSON and native AOT](../json-and-native-aot/)):

```json
{
    "status": "Unhealthy",
    "totalDuration": "00:00:00.0120000",
    "entries": {
        "database": {
            "data": {},
            "description": "The database did not answer.",
            "duration": "00:00:00.0100000",
            "status": "Unhealthy",
            "tags": []
        }
    }
}
```

A check's `data` values are written with the metadata the HTTP JSON options resolve for them; a value no JSON context knows is written
as its `ToString()`.

An exception can name servers, users and queries, so the report has nothing of one unless its reader may see it: not the exception, no
description or text in `data` that quotes its message or that of an exception inside it, and no value of `data` that is an exception. Anything
else a check says of itself is there, so don't put a secret in a description or a value. In Development, and for a request that comes in on
[the health port](#a-port-of-their-own), each entry of a check that failed with an exception also has the whole of it, its stack trace
included, as `exception`. `IncludeExceptions` decides it for every environment and port:

```json
{
    "LaunchPad": {
        "HealthChecks": {
            "IncludeExceptions": true
        }
    }
}
```

Whatever the report says, the exceptions are in the log: ASP.NET Core writes an event for each unhealthy check.

`LaunchPadHealthCheckResponseWriter.WriteAsync` is a `ResponseWriter` for a `MapHealthChecks` of your own too.

## A port of their own

Set `LaunchPad:HealthChecks:Port` and the health check endpoints move to that port:

```json
{
    "LaunchPad": {
        "HealthChecks": {
            "Port": 8081
        }
    }
}
```

or `LaunchPad__HealthChecks__Port=8081` in the environment. Then:

- Kestrel also listens on `http://*:8081`, next to the application's own addresses. Those come from `urls` (`ASPNETCORE_URLS`,
  `--urls`, `UseUrls`), else from `ASPNETCORE_HTTP_PORTS` and `ASPNETCORE_HTTPS_PORTS`, else Kestrel's default
  `http://localhost:5000`; LaunchPad adds the health port to them and writes the result back to `urls`. When the application declares
  `Kestrel:Endpoints`, which Kestrel prefers over `urls`, the port is added to Kestrel next to them.
- The health port serves the health check endpoints alone: anything else on it gets a 404, and so do the health check endpoints on any
  other port. This runs before any of the application's middleware.

The health port is plain HTTP.

The endpoints are kept apart only when the server really listens on the health port, which LaunchPad reads from the server's bound
addresses once it has started. When it doesn't, the health check endpoints answer on the application's own addresses, as they do with no
port, and the report has no exceptions outside Development. That happens when a `Listen` in code (`ConfigureKestrel`) overrides `urls`, under IIS or HTTP.sys, and on the in-memory test server,
so `WebApplicationFactory` tests of an application with a health port keep working.

## The options

`LaunchPadHealthCheckOptions` is bound from the `LaunchPad:HealthChecks` section by [Optionary](https://rocketsurgeonsguild.github.io/Optionary/),
without reflection. An application that references Optionary gets the section in its `appsettings.schema.json`, for completion and
validation in the editor. The options are validated with [LaunchPad's validation](../../concepts/validation/) when the host starts, so a port that is not a
port number, or a path that isn't one, stops the application with a message that names the setting. Code
can change them with `services.Configure<LaunchPadHealthCheckOptions>(...)`.

| Option              | Default                                        | Meaning                                                                                                      |
| ------------------- | ---------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| `Port`              | none                                           | The port the endpoints are served on, alone.                                                                 |
| `Path`              | `/health`                                      | The path of the health report. It starts with a slash and doesn't end with one.                              |
| `LivePath`          | `live`                                         | The liveness path, under `Path`.                                                                             |
| `ReadyPath`         | `ready`                                        | The readiness path, under `Path`.                                                                            |
| `IncludeExceptions` | none                                           | Whether the report has the exceptions of failed checks; when not set, in Development and on the health port. |
| `ResultStatusCodes` | `Healthy` 200, `Degraded` 200, `Unhealthy` 503 | The status code for each status, as `ResultStatusCodes:Degraded: 503`.                                       |

## Kubernetes probes

```yaml
containers:
    - name: api
      ports:
          - name: http
            containerPort: 8080
          - name: health
            containerPort: 8081
      env:
          - name: LaunchPad__HealthChecks__Port
            value: '8081'
      livenessProbe:
          httpGet:
              path: /health/live
              port: health
      readinessProbe:
          httpGet:
              path: /health/ready
              port: health
      startupProbe:
          httpGet:
              path: /health/live
              port: health
          failureThreshold: 30
          periodSeconds: 2
```

The .NET container images set `ASPNETCORE_HTTP_PORTS=8080`, which LaunchPad keeps when it adds the health port. A `Service` that only
exposes `http` keeps the health endpoints inside the cluster.
