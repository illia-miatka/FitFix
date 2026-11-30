---
title: 'Review — currency and compatibility of the versions in ARCHITECTURE-SPINE.md'
type: review
reviewer: 'an independent reviewer (Claude Code)'
target: ../ARCHITECTURE-SPINE.md
created: '2026-11-19'
scope: 'One question only: is every fixed decision confirmed by reality (registries, the web, the existing code), and not by the model''s memory.'
---

# Review: versions and compatibility

## Verdict

**The Stack table is confirmed in fact and clean: all 16 rows match the current latest
versions as of 2026-11-19.** This is a rare result — the versions were evidently checked, not
recalled. Outside the table, however, there are four places where the spine diverges from the
reality of the repository or keeps quiet about a dependency without which the build will not
assemble: **(1) .NET SDK 10.0.302 is the local version, not the current one (10.0.404), and `global.json`
does not pin it anyway; (2) xunit 2.9.3 is the v2 line in maintenance mode, with a stable
xunit.v3 4.0.3 available, and three other test packages in the repository are outdated and missing
from the table altogether; (3) the Stack has no `@types/*` and no `react-is`, which are mandatory for TypeScript 7 and
recharts 3; (4) the whole front-end part was checked against the registry only — Node is not
installed on the machine, `package.json` does not exist, and CI does not build the front end.**

Nothing in the spine is **invented** — no non-existent technologies, versions or images
were found.

## How it was checked

| What | By what |
| --- | --- |
| npm packages (11) | `curl https://registry.npmjs.org/<pkg>/latest` + full metadata (`peerDependencies`, `peerDependenciesMeta`, `engines`, publication dates) |
| NuGet | `https://azuresearch-usnc.nuget.org/query?q=packageid:<pkg>` + `api.nuget.org/v3-flatcontainer` |
| Garmin.FIT.Sdk target frameworks | the `.nupkg` 21.222.0 was downloaded and the contents of `lib/` checked |
| .NET | `dotnet --list-sdks`, `dotnet --list-runtimes`, Microsoft's `releases-index.json` |
| Node | `https://nodejs.org/dist/index.json` (the full release index, LTS code names) |
| Docker images | `hub.docker.com/v2/repositories/library/node/tags`, `mcr.microsoft.com/v2/dotnet/{aspnet,sdk}/tags/list` |
| Build and tests | `dotnet test FitFix.slnx` on the user's machine |
| musl compatibility | `@typescript/typescript-linux-x64` 7.0.2 was downloaded, the ELF header of the `tsc` binary examined |
| RFC 9457 | `rfc-editor.org/info/rfc9457` |
| Status of xunit v2/v3, TypeScript 7 | web search |

## Row by row: the Stack table

Marks: **(a)** confirmed in fact · **(b)** not confirmed / needs checking · **(c)** wrong.

| Spine row | Status | Fact |
| --- | --- | --- |
| .NET SDK (LTS) 10.0.302 | **(a)** exists and is installed locally; **(b)** as "current" — no | `dotnet --list-sdks` → `10.0.302`. But the current .NET 10 SDK is **10.0.404**, the runtime **10.0.15** (releases-index). Locally the runtime is 10.0.10. See finding no. 1 |
| ASP.NET Core 10.0 | **(a)** | .NET 10 is `lts`, `support-phase: active`, EOL **2028-11-14**. The runtime `Microsoft.AspNetCore.App 10.0.10` is installed. Choosing LTS over the available .NET 11 (STS) is justified |
| Garmin.FIT.Sdk 21.222.0 | **(a)** | The latest on NuGet (published 2026-11-17, two days before the spine). Garmin's official package. In `lib/`: `net46`, `netcoreapp2.0`, `netstandard2.0` → consumed from `net10.0` with no workarounds. Proven: `dotnet test` → **25/25 passed** |
| xunit 2.9.3 | **(a)** the version number; **(b)** as a choice | 2.9.3 really is the last in the v2 line, and it is the one in `FitFix.Core.Tests.csproj`. But v2 is in maintenance mode (new features only in v3); a stable **xunit.v3 4.0.3** exists. See finding no. 2 |
| Node.js (build only) 26.13.1 LTS | **(a)** | The newest 26.x; the LTS line **Lithium**. The latest at all is v27.0.0-alpha. Satisfies Vite 8's `engines` (`^20.19.0 \|\| >=22.12.0`) |
| React / react-dom 19.3.1 | **(a)** | Both `latest` = 19.3.1 (2026-10-14). `react-dom` peer: `react ^19.3.1` — matches exactly |
| Vite 8.3.8 | **(a)** | `latest` = 8.3.8. `engines.node: ^20.19.0 \|\| >=22.12.0`. Note: Vite 8 is on Rolldown (`dependencies`: `rolldown ~1.2.18`, `lightningcss`), esbuild only as an optional peer |
| @vitejs/plugin-react 6.3.0 | **(a)** | `latest` = 6.3.0 (2026-11-09), peer `vite ^8.0.0` → converges with 8.3.8. The peers `oxc-transform-react`, `@rolldown/plugin-babel`, `babel-plugin-react-compiler` are **all `optional: true`**, installing them is not mandatory |
| TypeScript 7.0.2 | **(a)** | `latest` = 7.0.2 (2026-07-08). The native (Go) compiler, binaries through `optionalDependencies` per platform; the CLI is still `tsc`. Compatibility with Vite/Tailwind is neutral (Vite does not type-check). But see findings no. 3 and no. 6 |
| tailwindcss / @tailwindcss/vite 4.3.5 | **(a)** | Both `latest` = 4.3.5. `@tailwindcss/vite` peer: `vite ^5.2.0 \|\| ^6 \|\| ^7 \|\| ^8` → Vite 8 is explicitly allowed |
| react-leaflet 5.0.0 | **(a)** the version; **(b)** as a bet on the future | `latest` = 5.0.0, peer `react ^19.0.0`, `leaflet ^1.9.0` → converges. But published **2024-12-14** — almost 2 years without releases. See finding no. 5 |
| leaflet 1.9.4 | **(a)** | `latest` = 1.9.4, published **2023-05-18**. In beta — `2.0.0-beta.5`; react-leaflet 5 does **not** accept it by its peer range |
| recharts 3.11.0 | **(a)** | `latest` = 3.11.0 (2026-11-17), the peer supports `react ^19`. But `react-is` is a **non-optional** peer. See finding no. 3 |
| lucide-react 1.76.0 | **(a)** | `latest` = 1.76.0, peer `react ... \|\| ^19.0.0` |
| `node:26-alpine` | **(a)** | The tag exists on Docker Hub, updated **2026-11-11**, multi-arch: `linux/amd64` + `linux/arm64/v8`. It now points to Alpine 3.24 (next to it are `26-alpine3.22/3.23/3.24`) |
| `mcr.microsoft.com/dotnet/aspnet:10.0-alpine` | **(a)** | The tag is in the MCR list (together with the `-composite`, `-extra`, `3.22/3.23/3.24` variants) |
| `dotnet/sdk:10.0` (in the mermaid diagram, not in the table) | **(a)** exists; **(b)** not in the Stack | The tags `10.0`, `10.0-alpine`, `10.0-alpine-aot` exist. This image is not in the Stack table — only in the packaging diagram |

## The compatibility matrix: everything converges

Checked against the actual `peerDependencies` / `engines`, not from memory:

| Pair from the request | Result |
| --- | --- |
| Vite 8.3.8 ↔ Node 26.13.1 | **OK.** `engines: ^20.19.0 \|\| >=22.12.0` |
| TypeScript 7.0.2 ↔ @vitejs/plugin-react 6.3.0 | **OK, but there is no link.** plugin-react transforms through oxc and has no TypeScript in its dependencies; TS 7 is needed only for a separate `tsc -b`. A version conflict cannot exist by construction |
| @vitejs/plugin-react 6.3.0 ↔ Vite 8.3.8 | **OK.** peer `vite ^8.0.0` |
| react-leaflet 5.0.0 ↔ React 19.3.1 | **OK.** peer `react ^19.0.0`, `react-dom ^19.0.0` |
| react-leaflet 5.0.0 ↔ leaflet 1.9.4 | **OK.** peer `leaflet ^1.9.0` (and this blocks Leaflet 2.x) |
| recharts 3.11.0 ↔ React 19.3.1 | **OK**, but `react-is ^19` is needed too |
| Garmin.FIT.Sdk 21.222.0 ↔ .NET 10 | **OK, proven by a build.** `netstandard2.0` → `net10.0`; 25 tests pass |
| @tailwindcss/vite 4.3.5 ↔ Vite 8.3.8 | **OK.** the peer contains `^8` |
| Building on Alpine (musl) | **OK, checked in fact.** The native `tsc` 7.0.2 for linux-x64 is a statically linked Go ELF: there is neither `PT_INTERP` nor `PT_DYNAMIC`, no `libc.so.6`/`GLIBC_` strings → it needs no musl. The other native dependencies publish musl builds: `@rolldown/binding-linux-{x64,arm64}-musl`, `@tailwindcss/oxide-linux-{x64,arm64}-musl`, `lightningcss-linux-{x64,arm64}-musl` |
| `ProblemDetails` (RFC 9457) | **(a)** The name and the number are right: "Problem Details for HTTP APIs", Proposed Standard, obsoletes RFC 7807 |

## Findings

### No. 1 — .NET SDK 10.0.302: the local version passed off as fixed — and not fixed **(c/b)**

The Stack table says `10.0.302`. The facts:

- The current .NET 10 SDK is **10.0.404**, the runtime **10.0.15** (Microsoft's `releases-index.json`). `10.0.302` is two feature bands behind.
- Locally `10.0.302` really is installed (and the runtimes 10.0.10) — that is, the number was taken from the machine, not from the web.
- `global.json` in the root: `{"sdk": {"version": "10.0.0", "rollForward": "latestFeature"}}` — so the project **deliberately does not pin** the feature band and will take the newest installed SDK. The Stack row promises a pin that the repository does not have.

This is the only place where the spine and the code directly contradict each other.
The fix: either `10.0.4xx` with the explanation "minimum" and a matching `global.json`, or remove the patch version
and write ".NET 10 (LTS), the feature band is not pinned — see `global.json`".

### No. 2 — The test stack: xunit v2 with no recorded decision, three packages outside the table **(b)**

| Package | In the repository | Current | In the Stack |
| --- | --- | --- | --- |
| xunit | 2.9.3 | 2.9.3 (the last v2) / **xunit.v3 4.0.3** | yes |
| Microsoft.NET.Test.Sdk | 17.14.1 | **18.12.0** | no |
| xunit.runner.visualstudio | 3.1.4 | **4.0.1** | no |
| coverlet.collector | 6.0.4 | **10.1.1** | no |

xunit v2 is officially in maintenance mode: new work goes only into v3, the stable line is `xunit.v3 4.0.3`
paired with `xunit.runner.visualstudio 4.0.1` and Microsoft.Testing.Platform (no VSTest host).
Staying on v2 is an acceptable choice (the tests are green), but it is **a decision that the document lacks**:
neither in the Stack, nor among the ADs, nor in Deferred. For a document that "fixes decisions" this is a hole.
Migrating v2 → v3 is cheap but not zero: `IAsyncLifetime` returns `ValueTask` instead of `Task`,
the package `xunit.abstractions` is removed, `ITestOutputHelper` moved into `Xunit`.

The fix: add all four test packages with versions to the Stack and one Deferred line
"xunit v2 → v3 — after the MVP", or move to v3 at once (the project has 25 tests, the migration cost is minimal).

### No. 3 — The Stack lacks dependencies without which the front end will not build **(b)**

- **`@types/react` 19.3.0, `@types/react-dom` 19.3.0, `@types/node` 26.6.6** — not mentioned. For TypeScript 7 this is not cosmetic: in 7.x `@types/node` is no longer pulled in automatically, the types must be declared explicitly (`compilerOptions.types`). `@types/node` is also an optional peer of Vite 8.
- **`react-is`** — a **non-optional** peer of `recharts` 3.11.0 (`peerDependenciesMeta` contains only `@types/react` as optional). Without it npm will report an unmet peer, and the build may fail.
- **`dotnet/sdk:10.0`** — the base image of the build stage, present in the mermaid diagram but not in the table of base images.
- No test or lint tool is named for the front end (vitest, eslint) — if that is intended, it is a Deferred line, not silence.

### No. 4 — The front-end stack never existed as files **(b)**

- `node`/`npm` are **not installed** on the machine (`command not found`); the repository has no `package.json`, no lock file, no `web/` folder, no `Dockerfile`.
- The spike admits it directly: "Node is not installed locally yet".
- So all the front-end versions are confirmed **against the registry only** — there was never an `npm install`, `vite build`
  or `tsc -b`. An example of what this does not catch: TS 7 with strict by default on fresh code,
  or an unmet peer `react-is`.
- Separately: the table fixes `Node.js 26.13.1`, while the image is named with the floating tag `node:26-alpine`
  (updated 2026-11-11, now Alpine 3.24). The pin in the table is decorative: a build tomorrow
  will take a different Node and a different Alpine base. The same for `aspnet:10.0-alpine`.
  The fix: either `node:26.13.1-alpine3.24` / a digest, or remove the patch pin and write that reproducibility
  is held by the lock file, not by the table.
- `Consistency Conventions` → `Tests`: "CI: GitHub Actions, `dotnet test` on every push". The front end
  is **neither built nor type-checked in CI at all**. Since Vite 8 (Rolldown/oxc) does not check types,
  a type error will fail nowhere — neither locally on `vite build`, nor in CI. A separate step
  `tsc -b --noEmit` is needed (and it, as checked above, works even on Alpine).

### No. 5 — react-leaflet 5 and leaflet 1.9: right today, a risk on the horizon **(b, not an error)**

`react-leaflet 5.0.0` is the latest stable, but published **2024-12-14** (~23 months ago);
`leaflet 1.9.4` — **2023-05-18**. In parallel `leaflet` has `2.0.0-beta.5`, which react-leaflet 5
does not accept by its peer range (`^1.9.0`). The versions in the spine are right, but this is the only
dependency of the stack with no signs of active maintenance. It is worth a Deferred line ("Leaflet 2.0 / the state of
react-leaflet — review before public hosting"), not a Stack fix.

### No. 6 — TypeScript 7 is fixed, its consequences are not **(b)**

TS 7 (the native Go compiler) is not just a faster 5.x: it inherits the breaking changes of TS 6
as hard errors, turns strictness on by default and changes the automatic wiring of `@types`.
The spine names the version and mentions neither a `tsconfig` policy nor that type-checking is a separate
step from the build. For a document whose task is to keep separately written parts
consistent, this is a missed invariant (AD level) or at least a line in Consistency Conventions.

## What is confirmed and raises no doubts

- All 16 rows of the Stack exist and equal the current latest versions (each checked separately).
- Both base images from the table exist with exactly these tags; `node:26-alpine` is multi-arch (amd64+arm64).
- Garmin.FIT.Sdk 21.222.0 really works with `net10.0` — not by metadata but by a green build and 25 tests.
- Building the front end on Alpine is feasible: all native binaries have a musl path (TS 7 is a static Go ELF).
- .NET 10 is LTS, active, EOL 2028-11-14; choosing LTS with .NET 11 STS available is right.
- None of the named technologies is invented or discontinued; the reference to RFC 9457 is correct.

## Recommended fixes to the spine (a minimal set)

1. `.NET SDK` — align with `global.json`: either `10.0.404` as a minimum, or drop the patch pin.
2. Add to the Stack: `Microsoft.NET.Test.Sdk 18.12.0`, `xunit.runner.visualstudio 4.0.1`,
   `coverlet.collector 10.1.1`, `@types/react 19.3.0`, `@types/react-dom 19.3.0`,
   `@types/node 26.6.6`, `react-is 19.3.1`, `dotnet/sdk:10.0`.
3. Record the decision on xunit (stay on v2 or move to v3 4.0.3) — in the Stack or in Deferred.
4. In `Consistency Conventions` → `Tests` add the front end to CI: `npm ci`, `tsc -b --noEmit`, `vite build`.
5. One line in Deferred: "Leaflet 2.0 / support of react-leaflet — review".
6. Define the build reproducibility policy: a lock file + whether image tags are pinned.
