# Work Log

Active journal for cross-session / cross-device continuity. Newest session on top.

---

## 2026-12-02 - 1.1.0 prep: missed tests, version bump, examples

- Version 1.1.0 in all version files (native CMake versions still hand-bumped; ROADMAP item stands).
- New tests: initial-population bounds (nsga2/nsga3/moead/moead_gen/sga), PSO memory continuation and
  non-finite params, NSGA-III on 3- and 8-objective DTLZ2, `archipelago.get_topology()`. C# 662/662,
  Java+Kotlin 593 pass / 0 fail.
- Handwritten API docs gate fixed (ExclusiveCloneAdapter). `docs/api-reference.md` still stale.
- All examples run against local 1.1.0 (C# via a scratch local NuGet feed; Java/Kotlin via a scratch
  Gradle dependency-substitution init script). Examples reference PUBLISHED packages as committed.
- The vcpkg x64-windows IPOPT DLL is unusable for testing (defaults to HSL, no libhsl.dll -> rc -12,
  same on 1.0.0). Use the Pagmo.NET.Ipopt companion payload instead (rc 0).
- Fixed: C#/Java archipelago examples now set an empty ring (migration events 0 -> 60-90).
- Native version: `native/cmake/PagmoNetVersion.cmake` resolves -DPAGMONET_VERSION > env PAGMONET_VERSION
  (set by the `_build-base-*` workflows from the release version) > the package version file; adds a Windows
  VERSIONINFO resource. Only two places to bump now: Directory.Build.props (x2) and gradle.properties (x2).
- `docs/api-reference.md` regenerated; ApiDocGen writes package-relative paths and the script always builds.
- Next: push and see what CI says (Linux/macOS, setup-swig action, version stamping + verify steps).

---

## 2026-12-01 (later) - SWIG 4.4.0 -> 4.5.1 (branch `swig-4.5.1`, on top of `pagmo-2.20-support`)

- Regenerating with 4.5.1 changes nothing but the version comment (+ C# zero-initialising the return
  variable, a documented 4.5.0 change). Same single warning (bfe `operator()`). Validated locally on
  Windows: C# 643/643, Java+Kotlin 577 pass / 0 fail.
- CI never pinned SWIG (choco/apt/brew, Ubuntu apt is old). Now pinned via `scripts/swig-version.txt` +
  `scripts/swig-checksums.txt`; `.github/actions/setup-swig` (Windows: official zip; Linux/macOS: source
  build via `scripts/install-swig.sh`, cached) is used by all workflows. NOT yet exercised on Actions or
  on Linux/macOS (no WSL here) - first CI run is the real test. To bump SWIG: change the version file and
  add both hashes.
- 4.5.x offers nothing that removes our hand-written tuple/log boilerplate (still no C#/Java std::tuple);
  `std_function.i` is C++->target only. Spike worth doing (independent of SWIG version): `%include` the
  pagmo algorithm headers directly instead of re-declaring each class in the per-algorithm `.i` (de/nsga2/
  nsga3/pso parse cleanly on 4.4.0 and 4.5.1; core classes population/problem/topology/archipelago do not).

---

## 2026-12-01 - pagmo 2.19.1 -> 2.20.0 upgrade (v1.0.0 is already RELEASED)

**Status correction:** `v1.0.0` was tagged 2026-08-12 (rc.1..rc.7 before it). Every "NOT yet validated /
Remaining TODO" list below this entry is historical - 1.0 has shipped.

**Pin decision:** upstream has no `v2.20.1` tag (changelog lists 2.20.1 as unreleased; it only adds an MBH
bounds fix), so the port pins **v2.20.0**. Take 2.20.1 when it is tagged.

Done (all local, Windows; nothing committed - Sam commits):
- `ports/pagmo2`: version 2.20.0, new SHA512, dropped `0002-find-tbb` and `0004-support-eigen3-5` (fixed
  upstream), rebased `0001-doxygen` and `0003-disable-werror` (now `0002-disable-werror`). Synced into
  `C:\src\vcpkg\ports\pagmo2` and rebuilt `x64-windows` + `x64-windows-static-md` there.
- `swig/pagmo/`: re-mirrored every header from the 2.20.0 tag (adds `algorithms/nsga3.hpp`,
  `detail/nsga3_impl.hpp`, `detail/reference_point.hpp`); hand-maintained `config.hpp` bumped to 2.20.0
  (and `<ciso646>` -> `<vector>` like upstream).
- New: `nsga3.i` (+ C# `nsga3.cs`, `AlgorithmInterop` entry, Java typemaps/`Nsga3LogLine`), `de.set_bfe`,
  `topology.num_vertices()`, `archipelago.get_topology_num_vertices()`.
- Java parity fix: `de` `getRawFields()` was missing `function_evaluation_difference`.
- Checked and NO change needed: Ipopt return-code enum (`native/ipopt_c_interface.h`) already matches
  upstream's 20-entry table; `archipelago.i` `require_topology_fits` guard is still needed (upstream only
  pads undersized topologies, never rejects oversized ones) - comment updated.
- Tests: 593 -> 643 C# tests, all passing. NSGA-II name assertion updated to the full 2.20 string.
- LICENSING / NOTICE / THIRD_PARTY_LICENSES bumped; embedded LGPL/GPL texts verified byte-identical
  (whitespace-normalised) to 2.20.0 `COPYING.*`.

Local-build notes: no `pwsh` 7 on this box; the SWIG regen script needs it (`?.`), so SWIG was run directly
(same args as the script - it does no post-processing). `scripts/build-native.ps1` runs under Windows
PowerShell 5.1 with `VCPKG_ROOT=C:\src\vcpkg`. To run C# tests put `native\win-build` on `PATH`.

Known/unrelated: `check-handwritten-api-docs.ps1` fails on 23 undocumented members in
`pagmoExtensions/archipelago.cs` (`ExclusiveCloneAdapter`) - pre-existing. `docs/api-reference.md` is stale
(generated 2026-04-18); regenerating it creates ~600 lines of unrelated churn, so it was left alone.

---

## 2026-07-15 (later) — rc1 reached publish (mac fix worked!); two GitHub-Release bugs; going to rc2

The arm64-only mac change worked — rc1 built + clean-roomed all platforms with no Intel-runner hang,
and reached the publish step. Then:
- **`release-dotnet.yml` `gh release create` referenced `pagmo.NET/CHANGELOG.md`** (doesn't exist; only
  `pagmo.NET/RELEASE_NOTES.md` does) → failed before the NuGet push, so **.NET never published**.
- **Multi-workflow race:** three workflows each `gh release create` the SAME tag, but a tag can only
  have one Release → "already exists" failures. **Partial publish:** Java publishes to GitHub Packages
  independently of the .NET failure, so **pagmonet4j / pagmonet4j-ipopt rc1 DID go out** (confirmed by
  user) — which is why we move to **rc2** rather than reuse rc1 (GitHub Packages is immutable).

**Fix:** all three `gh release create` → idempotent "create-if-absent, else `gh release upload
--clobber`", single shared Release per monorepo tag, title `pagmoNet <tag>`, notes from the existing
`pagmo.NET/RELEASE_NOTES.md`. (RELEASE_NOTES.md content is stale/beta — attaches fine, worth refreshing
before the real 1.0, not a blocker.) Pending commit: release-dotnet.yml, release-dotnet-ipopt.yml,
release-java-ipopt.yml. Then tag **v1.0.0-rc.2** (fresh version, no tag-delete needed; rc1's orphaned
Java packages + Release are harmless).

---

## 2026-07-15 — Kill the Intel-macOS-runner dependency (rc1 kept dying at the 24h queue limit)

rc1 went green on everything EXCEPT the `macos-13` (Intel) legs, which sat unscheduled and got
cancelled at GitHub's 24h job-queue cap → `publish` (gated on the full matrix) never ran. GitHub is
starving Intel macOS capacity, so "wait for a runner" isn't a dependable release mechanism. Removed the
release path's dependence on Intel runners entirely, WITHOUT dropping x86 *support*:

- **Base native was already fine** — `_build-base-*.yml build-macos` runs on `macos-latest` (arm64),
  builds the arm64 slice, cross-builds the x86_64 slice (`-DCMAKE_OSX_ARCHITECTURES=x86_64` +
  `x64-osx-static-pic`), and `lipo`s a universal binary. No Intel runner. (Was green in rc1.)
- **Companion payload (`native-macos` in both `-ipopt` workflows):** the `osx-x64` leg moved from
  `macos-13` → `macos-14` with `micromamba create --platform osx-64` (cross-fetch the Intel conda
  closure on an arm64 host). Safe because bundle-native-deps.ps1's macOS path only *inspects/rewrites*
  Mach-O (otool / install_name_tool / codesign) — it never executes the dylibs.
- **Clean-room `osx-x64` legs (4 matrices: base + companion, C# + Java):** dropped. The x64 slice is
  built+shipped, but native-Intel *runtime* validation is deferred to manual / a 1.0.x point release
  (user accepted: true Intel-only glitches are rare). Everything now runs on
  windows-latest/ubuntu-latest/macos-14 only — zero `macos-13` in the release path.

**Verified:** no `macos-13` left in release workflows; all 4 parse; base cross-compile already proven.
**NOT locally verifiable (no Mac) — watch on the next rc1 run:** the companion cross-conda
(`--platform osx-64` solve on arm64 + bundling osx-64 dylibs). Low risk (standard conda cross-platform
+ Mach-O-only tooling), but it's the one genuinely new mechanism. Build CI (`build-*.yml`) still
references `macos-13` for its own tests — left as-is; the release is what needed to be runner-independent.

Pending commit: the 4 `release-*.yml`. Then re-tag rc1 — should now complete end-to-end.

---

## 2026-07-13/14 — rc.1 release path: many latent bugs (never ran end-to-end post-monorepo)

Tagging v1.0.0-rc.1 surfaced a stack of latent release-only bugs (the release path was never green since
the monorepo consolidation; each fix uncovered the next). Nothing published at any point (all failed
before their publish steps). Fixes, in order found:

1. **C# native path** (`pagmo.NET/scripts/build-release-artifacts.ps1`): looked for the wrapper at the
   old submodule path `pagmo.NET/pagmoNet/native`; monorepo has it at `<root>/native`. Added a
   submodule-or-monorepo probe (`$pagmoNetRoot`). *(committed f43780f)*
2. **gradlew not executable**: both `gradlew` committed `100644`; CI `./gradlew` → exit 126. Set git
   `+x` (`git update-index --chmod=+x`). *(committed f43780f)*
3. **C# nupkg shipped NO native**: the csproj packs the native from `pagmo.NET/pagmoWrapper/{win-build,
   build}`, but `build-native.ps1` writes it to `<root>/native/...`. The local build script bridges
   this with a copy; the release script didn't → nupkg had no wrapper → even NLopt reported
   unavailable. Added the stage-copy to build-release-artifacts.ps1 (mirrors build-linux-artifacts.sh).
4. **C# managed assembly was x64-only** (`-p:Platform=x64` → Machine=Amd64) → `CS8012` /
   FileNotFoundException on osx-arm64. Set `<PlatformTarget>AnyCPU</PlatformTarget>` in Pagmo.NET.csproj.
5. **C# NLopt compiled OUT** (`native/CMakeLists.txt`): `/UPAGMO_WITH_NLOPT` was a compile OPTION,
   emitted AFTER the re-enable `-D` define, so `/U` always won (MSVC D9025) and `nloptGenerated.cxx`
   (guarded by `#if defined(PAGMO_WITH_NLOPT)`) compiled empty. Only an incremental build's cached
   .obj masked it. Fix: strip NLopt only in the `else` of `PAGMONET_WITH_NLOPT` (IPOPT still always
   stripped). **Java wrapper is NOT affected** — its SWIG NLopt binding is unguarded, confirmed present
   on a clean build.
6. **Java clean-room workflow**: `chmod +x gradlew` / `./gradlew` ran from repo root (gradlew is in
   `PagmoNet4j/`) → "No such file"; and neither base nor ipopt cleanroom passed `-PlocalRepo`, so the
   default `../localrepo` missed the artifact at `<root>/localrepo`. Fixed both `release-java.yml` and
   `release-java-ipopt.yml` to use `./PagmoNet4j[.ipopt]/gradlew` + `-PlocalRepo="$PWD/localrepo"`.

**Verified locally (clean Windows build of build-release-artifacts.ps1):** native IS in the nupkg
(`runtimes/win-x64/native/PagmoWrapper.dll`), NLopt export present with **zero D9025**, managed
Pagmo.NET.dll is **AnyCPU** (PE Machine=I386, CorFlags=ILOnly). Clean Java native build keeps its NLopt
binding. NOT locally verified: the Java clean-room end-to-end and the macOS universal-dylib injection
(CI will show these; mac native uses a separate release-workflow inject step at runtimes/osx/native).

Pending commit (round 2): build-release-artifacts.ps1 (copy), Pagmo.NET.csproj (AnyCPU),
native/CMakeLists.txt (NLopt), release-java.yml + release-java-ipopt.yml (cleanroom). Then re-tag rc.1.

---

## 2026-07-13 — OpenBLAS dedup (replaces the "hacking in a fix" libblas commit)

The earlier libblas fix (commit `0bfff9f`) bundled every DT_NEEDED name, which was correct but shipped
OpenBLAS TWICE (libblas.so.3 + liblapack.so.3, ~41 MB each) since libipopt names it under two aliases.
Replaced that waste with proper content-dedup in `scripts/bundle-native-deps.ps1`:

- **Linux + macOS**: after the closure is staged, SHA256-group the files; for any group of identical
  files shipped under >1 name, keep ONE copy under its SONAME / install-id basename (e.g.
  `libopenblas.so.0`) and repoint every bundled binary's aliased references at it
  (`patchelf --replace-needed` on Linux; `install_name_tool -change` on macOS). Symlinks would be the
  obvious move but don't survive nupkg/jar packing. Content-hash based ⇒ a **no-op when there is no
  duplication**, so it's safe on the untested macOS path.
- macOS also got a self-containment **warning** (not a throw like Linux's gate) — surfaces an
  incomplete closure without risking a false-positive blocking the macOS release before it's validated
  on real hardware.

**Validated (Linux, WSL full build, exit 0):** "de-duplicated 2 alias(es) -> libopenblas.so.0", both
clean-room solves passed (C# `PASS`, Java `f=0.0 CLEAN-ROOM PASS`), companions dropped ~13 MB each
(nupkg 58.8→45.5 MB, jar 57.2→44.2 MB), single `libopenblas.so.0` in the packaged artifacts. Re-staged
to Y `CSharp-Linux`/`Java-Linux`. **macOS**: dedup + warning added, script parses clean, but UNTESTED
locally (no Mac) — will be exercised by the RC macOS build + the user's real-Mac test.

Uncommitted at end of session: `scripts/bundle-native-deps.ps1`, `WORK_LOG.md`. Windows companion still
uses copy-all (small, ~13 MB); did not check it for the same dup — possible minor follow-up.

---

## 2026-07-12 — Java groupId rename: io.github.samthegliderpilot → io.github.pagmonet

User created the `pagmonet` GitHub org (for Maven Central `io.github.*` namespace verification) and
had the Java groupId/package renamed off his personal handle. **C# side unchanged** (its namespace is
`pagmo` / `Pagmo.NET`; author/copyright legitimately stay `samthegliderpilot`).

**Surgical rename — three prefixed identifier forms only**, so repo URLs / GH Packages publish URLs /
SCM / developer id+email (all bare `github.com/samthegliderpilot`, `id.set("samthegliderpilot")`, etc.)
were **preserved by construction**:
- `io.github.samthegliderpilot` → `io.github.pagmonet` (dotted: packages, groupId, gradle deps, mainClass)
- `io/github/samthegliderpilot` → `io/github/pagmonet` (fwd-slash paths: swig -outdir, mkdir)
- `io_github_samthegliderpilot` → `io_github_pagmonet` (JNI mangling; regenerated anyway)
- Plus a **backslash** path form `io\github\samthegliderpilot\pagmonet4j` in `regen-swig.ps1` that the
  fwd-slash sed missed — fixed separately (watch for `\`-delimited paths in any future rename).

Touched ~290 files (mostly checked-in SWIG-generated bindings) + moved 7 package dirs (core main/test/
generated, examples java+kotlin, kotlin-ext main/test). All swig `-package`/`-outdir` across the 4 java
workflows + `build-linux-artifacts.sh` + `regen-swig.ps1` now agree; gradle `group` updated in both
`gradle.properties`. Skipped `hs_err_pid*.log` crash-dump junk.

**Validated end-to-end** (WSL full build, exit 0): Java native regenerated with new JNI names, base
loaded with **no UnsatisfiedLinkError**, both clean-room solves passed (negative control + positive
IPOPT solve); fresh jar has all classes under `io/github/pagmonet/pagmonet4j/`, zero `samthegliderpilot`.

**Y-drive re-stage:** `Java-Linux/` refreshed — renamed jars + examples repackaged to the new package.
**Resolved 2026-07-13:** repo moved to the `PagmoNET` org monorepo `github.com/PagmoNET/pagmoNet`. All
repo/publish URLs updated to it — GH Packages publish URLs (core/companion/kotlin-ext), POM
`<url>`/`<scm>`/`issues`, C# `PackageProjectUrl`/`RepositoryUrl`, README/doc links, and the NuGet-readme
logo (`raw.githubusercontent.com/PagmoNET/pagmoNet/main/pagmo.NET/logo_small.png`). Author id/name/email
+ `<Authors>`/`<Copyright>` deliberately kept as `samthegliderpilot`.

### Windows Java jars rebuilt (new namespace) — "last local build before publishing"
User added JDK 21 at `C:\Programs\jdk-21` (also has jdk-25, but gradle toolchains match exact major →
21 is the CI-parity one; `:core` uses plain sourceCompat 17, no strict toolchain, so 21 builds it).
Installed **SWIG 4.4.1 on Windows via winget** (`SWIG.SWIG`; CMake `find_package(SWIG REQUIRED)` needs
it even with a pre-generated wrap.cxx). Steps: regen wrapper (new package) → `PagmoNet4j/scripts/build-native.ps1`
(JDK21 + cached vcpkg pagmo x64-windows-static) → `gradlew :core:clean :core:jar` (clean was REQUIRED —
a stale pre-rename `core/build/` produced a jar with new native but OLD-package classes) → companion
`gradlew jar` (pure payload; reused the 13 existing win-x64 IPOPT DLLs since conda env was gone).
`pagmonet4j.dll` exports `Java_io_github_pagmonet_...`, base jar = 193 pagmonet classes / 0 samthegliderpilot.
**Validated end-to-end on Windows:** Y `Java-Windows` example `ipopt` scenario solved (rc=0, f=4.2e-24).
Also fixed the hardcoded main class in the Y `run.ps1`/`run.sh` launchers (still said samthegliderpilot).
Both platforms' Java jars (Win + Linux) now renamed, staged to `local-packages*/java` and Y, validated.
mac artifacts + authoritative publish builds come from CI (release workflows already rename-consistent).

---

## 2026-07-12 — Linux companion missing OpenBLAS alias (libblas.so.3); bundler self-containment gate

Clean-box testing (user's Linux machine, genuinely no system BLAS) caught another real bug CI missed:
the `ipopt` example reported IPOPT "not available" on Linux for **both** .NET and Java, even though the
companion nupkg/jar were built with IPOPT. Base wrapper loaded fine — only `dlopen(libipopt.so.3)`
failed.

**Root cause:** `libipopt.so.3` has `DT_NEEDED` for **both** `liblapack.so.3` and `libblas.so.3`. On
conda-forge `nomkl`, both are aliases of one OpenBLAS blob (SONAME `libopenblas.so.0`; confirmed it
exports `cblas_dgemm`/`dgemm_`). The old Linux path in `bundle-native-deps.ps1` walked **`ldd`'s
resolved paths** and keyed by basename — so on the build box `libblas.so.3` either resolved to a
*system* BLAS (dropped by the in-SearchDir filter) or collapsed into `liblapack.so.3` by shared SONAME.
Only `liblapack.so.3` got bundled; a clean box asking for `libblas.so.3` by name → `dlopen` fails →
"not available." **CI never caught it**: the build-ipopt Linux job tests against apt
`coinor-libipopt-dev` + system BLAS, and even GitHub runners have a system `libblas.so.3`, so the
missing alias was silently borrowed. Verified in WSL: BEFORE, `libblas.so.3 => /usr/lib/.../libblas.so.3`
(system); adding a local copy → `libblas.so.3 => $ORIGIN/libblas.so.3`, not-found count 0.

**Fix (`scripts/bundle-native-deps.ps1`, shared by C#+Java release workflows AND local
`build-linux-artifacts.sh`):**
1. Linux now walks the closure by **DT_NEEDED name** via `patchelf --print-needed` (BFS, mirroring the
   macOS `otool -L` walk) instead of `ldd` resolved paths — so every alias a binary asks for is
   bundled as a real file, even when several map to one physical library. glibc core libs are an
   explicit skip-list; anything else not found in a SearchDir warns.
2. Added a **self-containment gate**: after staging, every DT_NEEDED of every bundled ELF must resolve
   to a bundled sibling or glibc core, else the build **throws**. Can't be fooled by a contaminated
   runner the way a clean-room can — this is the durable prevention.

Fixed the stale top-of-file doc that wrongly claimed BLAS "never appears in any static import table"
(true only for MKL/Windows dlopen-forwarders; on nomkl Linux OpenBLAS is a direct DT_NEEDED).

**Not yet done:** (a) rebuild Linux companions with the fixed bundler (user can re-run
`build-linux-artifacts.sh`, or CI release); note NuGet global-packages cache holds the old
`1.0.0-local` — clear it or bump version. (b) CI coverage gap: the Linux clean-room should install
ONLY the bundled release companion (no apt libipopt, ideally a BLAS-free image) and assert a solve +
self-containment. The bundler gate largely closes this regardless. (c) Size follow-up: OpenBLAS is now
duplicated (libblas.so.3 + liblapack.so.3, ~41 MB each); a `patchelf --replace-needed ... libopenblas.so.0`
pass could ship it once — deferred, correctness first.

**Immediate user unblock:** on the Linux box, in the dir holding `libipopt.so.3`,
`cp liblapack.so.3 libblas.so.3` (rpath `$ORIGIN` is already inherited) makes IPOPT work — confirms
the diagnosis on the real clean machine.

---

## 2026-07-09 — Deferred-loader bug (app-local libipopt) + Linux clean-box packages

Clean-box (WSL) testing caught a real bug the CI didn't: the offline C# clean-room reported "IPOPT
reports unavailable" on Linux even though `libipopt.so` was co-located with the wrapper and loaded
fine standalone.

**Root cause:** `dynamic_library.cpp` only did a bare-name `dlopen("libipopt.so")` / `LoadLibrary`,
relying on the OS search path. Windows' search includes the app dir (so it worked); CI worked only
because `coinor-libipopt-dev` put libipopt on the *system* path. But **Linux `dlopen` does NOT
search the caller's own directory**, so an app-local libipopt (dropped by the companion, offline) is
invisible. The plan's "search the wrapper's own dir" was never implemented.

**Fix (native, shared by C# + Java):** `dynamic_library.cpp` now resolves candidates relative to the
wrapper's own directory FIRST (`dladdr` on Unix — needs `_GNU_SOURCE`; `GetModuleHandleEx` on
Windows), then falls back to the OS search path. Validated on Linux: `pagmonet_ipopt_available()` and
`pagmonet4j_has_ipopt_support()` both return true with libipopt co-located only (not on any path),
and the delivered Linux C# nupkg runs a full solve (`PASS f=4.2E-24`). **This also fixes the
Linux/macOS release clean-rooms**, which would otherwise have failed the same way. Needs push.

**WSL Linux build (`scripts/build-linux-artifacts.sh`) — fixes made:** build on ext4 not `/mnt/c`
(cmake `configure_file` EPERM on drvfs); pack via `-p:PackageOutputPath` not `-o` (SDK
mis-translates `-o` to a bare MSBuild arg); strip CRLF from `gradlew` (Windows checkout → `env:
sh\r`); dedicated `ipopt-ob-env` conda env so `nomkl`/OpenBLAS can't be shadowed by a stale MKL env;
clear NuGet/.m2/gradle caches before the same-version verifications.

**Confirmed OK:** `dotnet run` DOES propagate a non-zero app exit code (tested 2→2, incl.
`-r linux-x64 --self-contained false`) — the clean-room gate is reliable.

**Closure scoping (DONE 2026-07-11):** replaced copy-all on Linux/macOS with a dependency-graph walk
from libipopt (Linux `ldd` is already transitive; macOS `otool -L` is direct-only so BFS). Key fact:
on conda-forge nomkl, `liblapack.so.3`/`.dylib` is a symlink to the OpenBLAS implementation (241
BLAS/LAPACK symbols) — directly linked, NOT runtime-dlopen'd (that was Windows/MKL only), so the walk
captures BLAS. Result: **105 libs / 216 MB -> 24 libs / ~43 MB** (both C# nupkg + Java jar), validated
on Linux — full solve + negative control pass for both. macOS uses the same otool-BFS (validated by
the macOS release clean-room in the dry-run). Windows stays copy-all (its conda `Library\bin` is
already minimal, 42 MB). Also fixed a stale-staging bug: `bundle-native-deps.ps1` now wipes its
OutputDir first, and `build-linux-artifacts.sh` scrubs carried-in staging dirs (a stale
staged-natives/win-x64 was contaminating the Linux jar).

**Remaining optional trim:** ~33 MB is ICU pulled via SPRAL (`libipopt -> libspral -> hwloc -> xml2
-> icu`), a linear solver we don't use. Dropping it (nospral conda ipopt, or `patchelf
--remove-needed libspral`) would reach ~30 MB but needs all-platform validation via the clean-room;
deferred.

---

## 2026-07-06/07 — Java Windows jar crash: root cause + static-CRT fix

**Symptom:** locally-built Windows `pagmonet4j` jar crashes the JVM with `EXCEPTION_ACCESS_VIOLATION`
in `msvcp140.dll+0x13080` at the first C++ call (`new_ipopt`). C# nupkgs are fine; CI Java is green.

**Root cause (conclusive, from the hs_err loaded-modules list):** the JVM loaded `msvcp140.dll` from
`C:\Program Files\Amazon Corretto\jdk17\bin\` — **v14.29** (2021) — *before* the system's **v14.50**.
The JNI is a dynamic-CRT (`/MD`) native built with a recent MSVC toolset (needs ~14.5x), so it binds
to Corretto's stale 14.29 and the export at `+0x13080` resolves wrong -> crash. CI is green because
**Temurin** doesn't bundle `msvcp140.dll` (uses the system redist, which matches). C# is fine because
.NET always resolves the *system* CRT. **This would bite real Corretto users**, even with CI-built jars.

**Fix (implemented):** build the Windows JNI with a **static CRT** so `pagmonet4j.dll` has NO
`msvcp140.dll` dependency at all -> immune to whatever CRT any JVM bundles.
- `PagmoNet4j/scripts/build-native.ps1`: Windows default triplet `x64-windows-static-md` ->
  **`x64-windows-static`**, and add `-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded$<$<CONFIG:Debug>:Debug>`
  (wrapper compiles `/MT` to match the static-CRT deps; CMP0091 is NEW at cmake 3.22).
- Java workflow vcpkg cache keys now also hash `PagmoNet4j/scripts/build-native.ps1` (they only hashed
  the C# `scripts/build-native.ps1` before — a latent bug — so the triplet change now busts + caches).
- C# stays `x64-windows-static-md` (unaffected; .NET resolves the system CRT).
- **Immediate workaround for testing without the rebuild:** run the jars under Temurin, not Corretto.

**RESOLVED + VERIFIED (static-CRT swing landed).** The first attempt at plain `x64-windows-static`
failed (CI: pagmo2 Debug build; local: `__imp_` link + a stale-cache red herring). Root causes and
fixes:
- Full static needs the **v143** toolset pinned (the unpinned default v145 produced dynamic-UCRT
  `__imp_` refs that won't link `/MT`) and **release-only** (pagmo2's `/MTd` Debug config fails on
  runners). Added overlay `triplets/x64-windows-static.cmake` (static CRT + `v143` + `VCPKG_BUILD_TYPE
  release`), mirroring the working `x64-windows-static-md`.
- Local link also hit a **stale cmake cache**: `win-build/CMakeCache.txt` kept `Pagmo_DIR` pointing at
  the old static-md tree after switching triplets → linked the `/MD` pagmo → RuntimeLibrary mismatch.
  `build-native.ps1` now **wipes `$buildDir` before configure** so a triplet switch can't stick.

Result: `dumpbin /dependents pagmonet4j.dll` → **only `KERNEL32.dll`** (no msvcp140/vcruntime140), and
a full clean-room IPOPT solve runs **`CLEAN-ROOM PASS  f=0.0` under Corretto 17** (the JDK that
crashed). The verified jars replaced the old ones in `local-packages/java/`.

**CI status:** the earlier CI failure (pagmo2 x64-windows-static Debug) should be fixed by the new
release-only/v143 overlay, but that's unconfirmed until pushed. The Java workflows inherit the triplet
via `build-native.ps1` and the cache keys already hash it (they'll bust + rebuild pagmo static once).
Also note the C# side stays `x64-windows-static-md` (unchanged) -- only the JNI went fully static.

---

## CI result 2026-07-06 — Linux `build-dotnet-ipopt` still red; robust code fix

After the v4 cache bump, Windows + macOS `build-dotnet-ipopt` went GREEN, but **Linux still failed**
with the same `pagmo::ipopt` redefinition (installed pagmo had `PAGMO_WITH_IPOPT` — the log shows
`Requested IPOPT components: header`). The `ports/pagmo2` port is correct (ipopt is NOT a default
feature; the portfile even sets `CMAKE_DISABLE_FIND_PACKAGE_IPOPT=ON` when ipopt isn't requested, to
stop pagmo auto-detecting a *system* IPOPT on Linux runners). So Linux's pagmo shouldn't have ipopt
— the v4 bump apparently didn't fully bust its cache / a system IPOPT slipped the guard.

**Stopped playing cache whack-a-mole and fixed it deterministically in our code.** Two of our headers
pulled in pagmo's real `<pagmo/algorithms/ipopt.hpp>` under `#if defined(PAGMO_WITH_IPOPT)`
(`native/algorithm_log_projections_more.h` + `swig/pagmo/pagmo.hpp`). On the normal `pagmo[nlopt]`
build those are compiled out (why Win/Mac pass), but when pagmo has ipopt they declare `class
pagmo::ipopt`, colliding with the SWIG alias `using ipopt = deferred_ipopt` **and** risking linking
EPL libipopt into the MPL-clean base. Both were **dead under deferred-load**: the ipopt log is
projected from `deferred_ipopt::get_log()` inline in `ipopt.i`'s `%extend`, and `Ipopt_GetLogEntries`
(the only consumer of the include) was unreferenced. **Removed both includes + `Ipopt_GetLogEntries`;
kept the `IpoptLogEntry` struct** (still used by the `%extend`). Now nothing includes pagmo's real
ipopt.hpp, so the collision is impossible regardless of the installed pagmo's features, and the base
can't accidentally link IPOPT. Compile-checked locally (native rebuilt clean). Kept the v4 cache
bump as belt-and-suspenders. Needs a push to confirm Linux.

---

## CI result 2026-07-05 — `build-dotnet-ipopt` red (stale vcpkg cache), fixed

First push after the rework: `pagmo.NET`, `PagmoNet4j`, `PagmoNet4j.ipopt` GREEN;
`pagmo.NET.ipopt` (the `build-dotnet-ipopt.yml` BUILD workflow) RED on all 3 OS with the
`pagmo::ipopt` redefinition (`GeneratedWrappers.cxx:3801 C2371` / conflicting `using ipopt =
::pagmoNet::deferred_ipopt` vs pagmo's real `class pagmo::ipopt`).

**Root cause (not a code bug): a stale vcpkg binary cache.** `build-native.ps1` without `-WithIpopt`
installs `pagmo2[nlopt]` (no ipopt), so a *fresh* pagmo has no `class pagmo::ipopt`. But
`build-dotnet-ipopt.yml`'s cache key was `...-ipopt-v2-` (Windows) / versionless (Linux) and did
NOT hash `build-native.ps1`, so it kept restoring a **superset-era `pagmo2[ipopt]` tree**. That
pagmo's installed `config.hpp` `#define`s `PAGMO_WITH_IPOPT` (defeating our command-line
`-UPAGMO_WITH_IPOPT`), which un-guards `class pagmo::ipopt` → collides with the SWIG alias. The tell
in the log: `Requested IPOPT components: header` / `Creating the 'pagmo::IPOPT::header' imported
target` come from *pagmo's own* CMake config, which only fires when pagmo was built with ipopt. The
three green jobs used caches that had already busted (`build-java-ipopt` is `-v3-` and hashes
`build-native.ps1`; the base jobs use the `-dotnet-`/`-java-` keys, all `pagmo2[nlopt]`).

**Fix:** bumped all three `build-dotnet-ipopt.yml` vcpkg cache keys to `-v4-` and aligned the hash
to `ports/**, triplets/**, native/CMakeLists.txt, scripts/build-native.ps1` (matching the green
jobs) so the stale tree can't restore and future feature changes auto-bust. Needs a re-push to confirm.

**Residual fragility (post-1.0 hardening candidate):** the SWIG `using ipopt = deferred_ipopt`
alias will always collide if the *installed* pagmo has the ipopt feature. Deterministic cache
hygiene avoids it (no workflow builds `pagmo2[ipopt]` anymore), but a truly robust fix would stop
depending on pagmo never having ipopt — e.g. present the C# type as `pagmo.ipopt` via SWIG
`%rename` without a C++ `using pagmo::ipopt`. Risky (touches the green base SWIG surface); deferred.

---

## Session 2026-07-05 — Release `*-ipopt` workflow rework (deferred-load IPOPT)

### Where we are in the big picture
The UDA-ipopt pivot (runtime `dlopen` of libipopt instead of compile-time linking) is
**landed and green for the BUILD workflows** (base + `*-ipopt`, all 3 OS). The base packages are
MPL-clean (no EPL linked); the `ipopt` algorithm ships in the base and loads libipopt at runtime.
This session reworked the **RELEASE** workflows off the old "superset" model.

### The model these release workflows now implement
The companion packages (`Pagmo.NET.Ipopt`, `PagmoNet4j.ipopt`) are **pure EPL-2.0 native
payloads**: they ship ONLY libipopt + its dependency closure (MUMPS / OpenBLAS / gfortran
runtime), no pagmo, no managed/Java code, no wrapper. The base package carries the `ipopt`
algorithm; the companion just supplies the library it dlopen's, dropped into the SAME
`runtimes/<rid>/native` (C#) / `natives/<rid>` (Java) dir as the base wrapper.

Consequence: **the companion release builds NO native wrapper** — no vcpkg, no build-native, no
SWIG-with-ipopt. Each platform job only assembles conda-forge's libipopt closure. Much simpler
than the superset it replaces.

### KEY DECISION — in-run reusable base build + fully-offline clean-room
The companion's clean-room gate must prove *base + companion together*, so it needs a real base
package. Sam did not want to publish just to test. **Chosen approach (over base-first-ordering):**
build the base *in the same run* and stage it into a local feed alongside the companion, so the
clean-room is fully offline and a dry-run publishes nothing.

To avoid duplicating the base build YAML, the base native-build + pack is factored into a
**reusable `workflow_call` workflow**, called by BOTH the base release and the companion release:
- `_build-base-dotnet.yml` → uploads `base-package` (base .nupkg, all RIDs injected).
- `_build-base-java.yml` → uploads `base-maven-repo` (base localrepo with the base jar + natives).

`release-dotnet.yml` / `release-java.yml` were refactored to CALL these (single source of truth;
they then run the base-only clean-room + publish). `release-*-ipopt.yml` also call them via a
`base:` job, then the clean-room downloads BOTH the base artifact and the companion into ONE local
feed and resolves offline (`<clear/>` + local feed only; no NuGet.org / GitHub Packages).

Tradeoff (accepted): the companion release now rebuilds the base natives during its run (vcpkg ×3
OS), so it's slower — but it's self-contained and needs no publish to test. Superseded the earlier
base-first idea (which required publishing base first + a live feed in the gate).

### Files changed this session (reusable-base + offline-gate refactor)
- `.github/workflows/_build-base-dotnet.yml`, `_build-base-java.yml` — **NEW** reusable
  (`workflow_call`) base native-build + pack; upload `base-package` / `base-maven-repo`.
- `.github/workflows/release-dotnet.yml`, `release-java.yml` — **refactored** to `meta → base
  (uses reusable) → cleanroom → publish`. Behaviour-preserving (base clean-room + publish unchanged
  in intent), just sourcing the build from the reusable. **These base releases were green before;
  the refactor is the main regression risk — watch them in CI.**
- `.github/workflows/release-dotnet-ipopt.yml`, `release-java-ipopt.yml` — added a `base:` job
  (reusable) and made the clean-room OFFLINE (downloads base + companion into one local feed;
  `<clear/>` + local feed only). Renamed the companion payload artifacts `native-<rid>` →
  **`ipopt-payload-<rid>`** so the pack's `pattern:` no longer also matches the reusable base
  build's `native-windows/linux/macos-universal` artifacts (that collision would have packed base
  wrapper libs into the companion payload — caught before it shipped).
- `PagmoNet4j.ipopt/cleanroom/build.gradle.kts` — reverted to offline (base + companion both from
  `../localrepo`); dropped the GitHub Packages resolution repo.
- `pagmo.NET.ipopt/cleanroom/CleanRoom.csproj` — comment: offline, one local feed with base+companion.

### Earlier this session (payload model + bundle script)
- `scripts/bundle-native-deps.ps1` — **rewritten** as a uniform closure-stager. Dropped the
  `-WrapperPath` param (companion ships no wrapper); now `-OutputDir` + `-SearchDir` only. Copies
  ALL non-system shared libs from the conda env (import-walk can't see conda's runtime-loaded BLAS —
  see the header comment). Per-platform fixups: Windows none; **Linux now patchelf `--set-rpath
  $ORIGIN`** (was a no-op before — the old static assumption is dead); **macOS now copy-ALL** dylibs
  then `@loader_path` rewrite + ad-hoc codesign (was an insufficient otool-walk).
- `pagmo.NET.ipopt/Pagmo.NET.Ipopt.csproj` — **BUG FIX**: pack glob used
  `PackagePath="%(RecursiveDir)"` which NuGet treats as a *directory* and re-appends the source
  path under it → doubled `runtimes/<rid>/native/runtimes/<rid>/native/*.dll`. Changed to
  `PackagePath="%(RecursiveDir)%(Filename)%(Extension)"` (full file path → verbatim). Verified single-level.
- `.github/workflows/release-dotnet-ipopt.yml` — **rewritten** to the payload model (conda `ipopt
  nomkl` → bundle → pack → clean-room(local+nuget.org) → publish). No vcpkg/build-native.
- `.github/workflows/release-java-ipopt.yml` — **rewritten** likewise (conda `ipopt nomkl` → bundle
  → gradle payload jar → clean-room → GitHub Packages). No vcpkg/build-native/superset SWIG.
- `PagmoNet4j.ipopt/cleanroom/build.gradle.kts` — added the base's GitHub Packages repo (with
  `GITHUB_ACTOR`/`GITHUB_TOKEN` creds) so the clean-room resolves the base `pagmonet4j`.
- `pagmo.NET.ipopt/cleanroom/CleanRoom.csproj` — comment updated (feed now includes nuget.org for base).

### Validated LOCALLY (Windows only)
- Bundle script Windows path against the OpenBLAS conda env (`C:\ipopt-ob-env`): **13 DLLs, 42 MB**,
  no VC-runtime leak. (< NuGet's 250 MB limit; MKL would be ~570 MB — hence `nomkl`.)
- `dotnet pack Pagmo.NET.Ipopt` with `PagmoNativePackDir` pointed at the exact post-download tree
  shape (`.../runtimes/win-x64/native/*`): nupkg has correct single-level `runtimes/win-x64/native/*.dll`,
  a `Pagmo.NET 1.0.0` dependency, EPL-2.0 license, and no managed lib.
- (Earlier session) full clean-room solve on Windows with only the 42 MB payload on PATH, conda
  fully excluded — exit 0, f 46.8 → 0.0, rc 0.

### NOT yet validated — needs CI (Sam pushes; I can't run Actions or build Java locally)
1. **Linux bundle branch** — new patchelf `$ORIGIN` logic; needs `apt-get install -y patchelf`
   (added to the workflow). Never run.
2. **macOS bundle branch** — new copy-all + `@loader_path` + codesign; the "verify nothing resolves
   outside the package dir" step should catch escapes. Never run.
3. **`upload-artifact@v4` rid-path preservation** — relying on single-directory `path: staged/`
   preserving the `<rid>` subtree (LCA-collapse only bites with wildcards/multi-path). If the rid
   prefix vanishes, add a sibling marker file directly under `staged/` to raise the LCA.
4. **Whole Java release** — I can't build the JNI locally (PAGMO_STATIC_BUILD vs dynamic pagmo
   `island_factory`). The payload-jar assembly, the `staged-natives/<rid>` → `natives/<rid>` bundling
   (rootProject = `PagmoNet4j.ipopt`; download target is `PagmoNet4j.ipopt/staged-natives`), and the
   clean-room base resolution from GitHub Packages are all unexercised.
5. **Companion clean-rooms end-to-end** on Linux/macOS for both ecosystems.

### Remaining TODO (this workstream)
- [ ] Push and iterate the two reworked release workflows through CI until green (esp. Linux/macOS
      bundle + Java end-to-end).
- [ ] Reshape/confirm the clean-room gate covers base-only (BYO error) AND base+companion. Base-only
      lives in the base releases; base+companion is the companion clean-room reworked here.
- [ ] Final Consistency Pass (see `.ai/1.0_RELEASE_CHECKLIST.md`): purge remaining "superset"
      language in READMEs/CHANGELOGs/`.ai/AGENT.md`; refresh companion NOTICE against the real 42 MB
      closure (13 libs enumerated above); base LGPL relink materials.
- [ ] Version single-source (G) — largely done; re-verify base+companion move together on one bump.

### Constraints / reminders
- Do NOT git commit or push — Sam does that and reports CI results.
- `OLD_IGNORE/` is dead; `pagmoNet/` is THE repo.
- Local tools: pwsh 7 at `C:\Users\enfor\.dotnet\tools\pwsh.exe`; conda envs `C:\ipopt-env` (MKL) and
  `C:\ipopt-ob-env` (OpenBLAS, the shippable one); vcpkg pagmo at `C:\src\vcpkg\installed\x64-windows`.
