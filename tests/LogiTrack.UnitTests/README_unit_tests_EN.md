# Running the LogiTrack unit tests

Install a .NET SDK that supports `net10.0` and the XML solution format (SDK 10 or later). From the repository root, run:

```powershell
dotnet test tests/LogiTrack.UnitTests/LogiTrack.UnitTests.csproj -c Release
```

The command restores NuGet packages, builds the projects and runs xUnit.net. A successful run reports zero failed tests and exits with code 0. To run one group, append `--filter FullyQualifiedName~OrderCacheTests`.

| Directory | Coverage |
| --- | --- |
| `Models` | Stock quantity, order membership and summary text |
| `Contracts` | Inventory field validation and order item IDs |
| `Controllers` | Cache hits, invalidation after writes, a read overlapping a deletion, and five-minute absolute expiry using a controlled clock |
| `Auth` | JWT signature validation, issuer, audience, assigned roles and token lifetime |

The unit tests run in memory. To also exercise the HTTP pipeline, SQLite transactions, role restrictions and recovery across process restarts, follow the [end-to-end test instructions](../../README_EN.md#phase-5-verification).
