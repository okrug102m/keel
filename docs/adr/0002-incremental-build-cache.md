# ADR 0002: What the build reuses, and what it must not be configured with

- Status: accepted
- Date: 2026-11-26
- Scope: the solution build (`Directory.Build.props`, `build/*.props`, `scripts/build-benchmark.sh`)

## Context

The 5.1.0 debt list ends with the incremental build. Stage 3.1 made every generator model value-equal
(`EquatableArray<T>` instead of `ImmutableArray<T>`), so a pipeline step whose input did not change reports
`Cached` instead of `Modified`; that removed the rewriting of every generated file on every compilation. What
remained was the other half of the question: does an ordinary build actually reuse that, and is there a
project setting that would make the *repeat* build faster?

The two builds a developer and the CI run are different things:

- a clean build — no `bin/`, no `obj/`, so NuGet restore runs and every project compiles;
- an incremental build — one source file touched, everything else has to be taken from the previous run.

A setting that only copies generated sources somewhere is easy to mistake for a cache. This record fixes what
is reused, what was deliberately not configured, and the numbers the claim rests on.

## What is reused today

1. **MSBuild up-to-date checks.** `CoreCompile` is skipped for every project whose inputs did not change.
   Checked directly: a build with nothing touched rewrites no intermediate assembly, and touching a single
   file of `tests/Keel.Tests` recompiles that project only (the other twelve are up to date). Touching a
   file of `src/Keel` recompiles the projects that reference the changed `Keel.dll` — that is the
   dependency graph, not a lost cache.
2. **Generator pipeline caching inside a compilation.** The models of all nine core pipelines and of the
   property generator compare by value, so `RegisterSourceOutput` is not run again when nothing it reads
   changed. `RegisterSourceOutput` receives an equal model and reports `Cached`; the generated text is not
   rewritten. Two checks in `IncrementalGenerationTests` and `IncrementalPropertyGenerationTests` pin this:
   one for two runs over the same trees, one for a run with an unrelated file added to the compilation (the
   shape every ordinary edit of another file has).
3. **Shared compilation.** `VBCSCompiler` is on by default (`UseSharedCompilation` is not set anywhere in the
   repository; a compiler server process is what actually compiles). It keeps the compiler, the generator
   assemblies and the framework loaded between `dotnet build` invocations, so repeated builds do not pay for
   loading and JIT again. This is the only reuse Roslyn offers across separate builds: an incremental
   generator driver is not persisted, so the cache of point 2 lives inside one compilation.

## What was deliberately not configured

- **`EmitCompilerGeneratedFiles` / `CompilerGeneratedFilesOutputPath`** — writes the generated sources to
  disk. It does not keep analyzer state, does not affect the up-to-date check, and adds I/O plus a folder of
  files that must then be git-ignored. The written files are not inputs of `CoreCompile` either, so nothing
  downstream becomes cheaper. It is a debugging aid for a generator, not a cache.
- **`Deterministic`** — already `true` in `build/Style.props`. It makes the same input produce the same
  binary; it changes neither the amount of work nor what is reused.
- **`UseSharedCompilation`** — default `true`; the observed `VBCSCompiler` process confirms it is in effect.
  Setting it explicitly would only restate the default.
- **MSBuild server / node reuse** — process-level switches of the CLI (`DOTNET_CLI_USE_MSBUILD_SERVER`), not
  repository properties; parallel build and node reuse are already on. A repository switch would change the
  behaviour of every build without saying anything about this code base.
- **`ArtifactsPath` / a shared `BaseIntermediateOutputPath`** — moves the outputs, does not reduce the work,
  and drags in an unrelated risk: the packaging scripts read `bin/`.

The stage therefore adds no build property. Adding one that cannot be shown to shorten the repeat build would
be a permanent piece of unexplained configuration.

## Measurement

`scripts/build-benchmark.sh` runs the two builds alternately, ten times each, and fails when the incremental
median is not at least 25 % below the clean one. A clean run deletes every `bin/` and `obj/` of `src`, `tests`
and `samples` and then runs `dotnet build Keel.sln -c Release` (the implicit restore is part of it, as on a
fresh checkout); an incremental run touches `src/Keel/Services/Composition/ViewLocator.cs` and builds again.
Every run is timed with `date +%s%N`; the table of runs, a summary and the log of every build stay in
`artifacts/build-benchmark/<label>/` (ignored by git).

Machine of the numbers below: 4 vCPU of an Intel Core i5-8500 @ 3.00 GHz, 39 GiB RAM, Linux 7.0.14 (a
Proxmox host, load average 7.1–12.9 from other tenants during the two sets), .NET SDK 10.0.404, commit
`a2374a7` plus the uncommitted work of stages 1.1–3.1 and of this stage.

First set, the tree with the new checks but before this record and the script (ten runs):

| Build | Min, ms | Median, ms | Max, ms | Spread |
| --- | --- | --- | --- | --- |
| clean | 14049 | 14733 | 15754 | 11.6 % |
| incremental | 6157 | 6536 | 7079 | 14.1 % |

The incremental median is 2.3 times below the clean one (55.6 % less time).

Second set, after the script and this record were added — no project file, props file or compiled source
changed in between (ten runs):

| Build | Min, ms | Median, ms | Max, ms | Spread |
| --- | --- | --- | --- | --- |
| clean | 14498 | 15099 | 15773 | 8.4 % |
| incremental | 5888 | 6299 | 6869 | 15.6 % |

The incremental median is 2.4 times below the clean one (58.3 % less time). The clean median moved by
+366 ms (+2.5 %) between the two sets; a permutation test over the twenty values gives p = 0.081, i.e. the
shift is not significant at 5 %, and it has no cause in the tree: the second set differs from the first by a
bash script and a markdown file, neither of which is an input of any project. Both sets were taken on a
shared host whose load average moved between 7 and 13 during the hour and is recorded per run in
`runs.tsv`; that is the source of a ±7 % swing in either direction. The incremental set moved by −238 ms
(p = 0.038) for the same reason, in the opposite direction.

The spread of the first probe of the day (a single clean build of 19.5 s on the same machine) shows how much
the host matters: the numbers above are only comparable within one session, which is why the script repeats
both builds in one run rather than comparing against a stored value.

### Negative control

The check has to be able to fail, otherwise it proves nothing. `BUILD_ARGS=--no-incremental` makes the second
build redo every target, i.e. it removes exactly the reuse the acceptance talks about:

```
$ BUILD_ARGS=--no-incremental ./scripts/build-benchmark.sh 3 control-no-incremental
build         min, ms   median  max, ms   spread
clean           14474    14617    15461     6.8%
incremental     13172    14070    14474     9.3%

incremental is 1.0x faster than clean (median), 3.7% against a required 25%
FAILED: the build no longer reuses the outputs of the previous run.
$ echo $?
1
```

So the threshold is not a formality: a build that ignores its cache lands at 1.0x and turns the script red.

## Consequences

- The acceptance of this stage is one command: `./scripts/build-benchmark.sh 10` — exit code 0 means the
  incremental build is at least 25 % faster than the clean one.
- No build property, package version or `build/Version.props` entry changed, so the clean build cannot have
  become slower by construction; the two ten-run sets above are the evidence and are meant to be repeated on
  the reviewing machine rather than trusted.
- The check is not part of CI: timing on a shared runner is noise, and CI builds a single state of the tree
  where there is no previous run to reuse. It is a local diagnostic and a documented acceptance command.
- The generator-level half of the contract is covered by unit tests (`IncrementalGenerationTests`,
  `IncrementalPropertyGenerationTests`), which do run in CI.
