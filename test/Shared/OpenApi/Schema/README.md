# The OpenAPI JSON schemas

The files are the ones published at [spec.openapis.org](https://spec.openapis.org/), unchanged, from
[OAI/spec.openapis.org](https://github.com/OAI/spec.openapis.org) at commit `20c5433b4dbc51e5052207ab9b88565bfa96d81c`. They are licensed under the
Apache License 2.0 ([`LICENSE`](LICENSE)). Only the tests use them; no package contains them.

| File                           | Published at                    | What it describes                                                                   |
| ------------------------------ | ------------------------------- | ----------------------------------------------------------------------------------- |
| `openapi-3.2-schema-base.json` | `oas/3.2/schema-base/2026-11-12` | An OpenAPI 3.2 document and the Schema Objects in it: the other three 3.2 files together |
| `openapi-3.2-schema.json`      | `oas/3.2/schema/2026-11-12`      | An OpenAPI 3.2 document, without its Schema Objects                                 |
| `openapi-3.2-dialect.json`     | `oas/3.2/dialect/2026-02-26`     | The JSON Schema dialect of a Schema Object                                          |
| `openapi-3.2-meta.json`        | `oas/3.2/meta/2026-02-26`        | What OpenAPI adds to JSON Schema: `discriminator`, `xml` and so on                  |
| `openapi-3.0-schema.json`      | `oas/3.0/schema/2024-10-18`      | An OpenAPI 3.0 document, Schema Objects included                                    |

A new version of a schema has a new date, and names the dates of the ones it refers to. Replace the files together.
