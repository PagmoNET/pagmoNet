# PagmoNet4j.ipopt

The IPOPT (Interior Point OPTimizer) native runtime for [PagmoNet4j](https://github.com/PagmoNET/pagmoNet). This is a **pure native payload**: it bundles the `libipopt` shared library and its dependency closure (MUMPS, OpenBLAS, the GCC runtime) and nothing else. The base `pagmonet4j` artifact already contains the `ipopt` algorithm, which loads this library at runtime via `dlopen`; this artifact simply supplies it so the algorithm works out of the box.

Add it **alongside** `pagmonet4j` (this artifact depends on the base — you get both). If you would rather bring your own IPOPT (a system install, or the `PAGMONET_IPOPT_LIBRARY` override), use the base `pagmonet4j` artifact on its own.

IPOPT is a gradient-based interior-point solver for large-scale nonlinear constrained optimization. It requires the problem to supply gradients (`has_gradient()` returns `true`).

> **Working in C# / .NET?** The equivalent companion is **[Pagmo.NET.Ipopt](https://github.com/PagmoNET/pagmoNet)**.

## Requirements

- JDK 17+
- The base **`pagmonet4j`** artifact (a dependency of this one — resolved automatically)
- No separate IPOPT installation required — the native binaries are bundled here and extracted at load time
- **JDK 24+**: pass `--enable-native-access=ALL-UNNAMED` to your own app's `java` launch (this artifact
  loads native code via JNI, and the JVM warns — and will eventually hard-fail — without it). See
  [PagmoNet4j's README](../PagmoNet4j/README.md#native-access) for details; this has to be set in your
  application, since a dependency can't grant it for you.

## Installation

Add the GitHub Packages repository and dependency to your `build.gradle.kts`:

```kotlin
repositories {
    maven {
        url = uri("https://maven.pkg.github.com/PagmoNET/pagmoNet")
        credentials {
            username = providers.gradleProperty("gpr.user").orElse(System.getenv("GITHUB_ACTOR") ?: "").get()
            password = providers.gradleProperty("gpr.token").orElse(System.getenv("GITHUB_TOKEN") ?: "").get()
        }
    }
}
dependencies {
    implementation("io.github.pagmonet:pagmonet4j-ipopt:1.1.0")
}
```

> **GitHub Packages auth**: Create a [personal access token](https://github.com/settings/tokens) with `read:packages` scope and store it as `gpr.token` in `~/.gradle/gradle.properties`.

## Usage

```java
import io.github.pagmonet.pagmonet4j.*;
import io.github.pagmonet.pagmonet4j.problems.ManagedProblemBase;

class MyProblem extends ManagedProblemBase {
    @Override public DoubleVector fitness(DoubleVector x) { /* ... */ }
    @Override public PairOfDoubleVectors get_bounds()     { /* ... */ }
    @Override public boolean has_gradient()               { return true; }
    @Override public DoubleVector gradient(DoubleVector x){ /* ... */ }
}

try (MyProblem prob = new MyProblem();
     ipopt algo = new ipopt();
     population pop = new population(prob, 1L, 42L);
     population evolved = algo.evolve(pop)) {

    System.out.printf("champion f = %.6f%n", evolved.champion_f().get(0));
}
```

### Useful IPOPT options

| Option | Method | Description |
|---|---|---|
| `tol` | `set_numeric_option` | Convergence tolerance (default `1e-8`) |
| `max_iter` | `set_integer_option` | Maximum iterations (use `set_integer_option_u64` for values above `int` range) |
| `linear_solver` | `set_string_option` | `mumps` (default when available), `ma27`, `ma57`, `ma86`, `ma97` |
| `hessian_approximation` | `set_string_option` | `exact` or `limited-memory` (L-BFGS) |

### Known limitations

- **Linear solver: MUMPS only (SPRAL / HSL not included).** This package bundles the prebuilt
  **conda-forge `ipopt`** binary as-is, so its linear-solver set is conda-forge's build decision, not
  ours: conda-forge builds IPOPT with the open-source **MUMPS** solver (the standard default) and
  without SPRAL or the license-restricted HSL (MA27/MA57/…). MUMPS covers general nonlinear
  constrained problems. If you specifically need SPRAL or HSL, build your own IPOPT with them and
  point `PAGMONET_IPOPT_LIBRARY` at it.

## License

This package is licensed under the **EPL-2.0**, matching IPOPT. See [LICENSE](LICENSE) and [NOTICE](NOTICE).

## Related

- [PagmoNet4j](https://github.com/PagmoNET/pagmoNet) — base Java/Kotlin bindings
- [pagmoNet](https://github.com/PagmoNET/pagmoNet) — shared SWIG + native bridge
- [pagmo.NET.ipopt](https://github.com/PagmoNET/pagmoNet) — C# equivalent
