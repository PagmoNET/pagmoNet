# Roadmap

## Post-1.0

- **Publish the Java packages to Maven Central (in addition to, or instead of, GitHub Packages).**
  GitHub Packages' Maven registry doesn't render a description or README on the package page —
  confirmed empirically: `pagmonet4j`, `pagmonet4j-kotlin`, and `pagmonet4j-ipopt` all show "No
  description available yet" despite each POM already setting `description` (see the three
  `build.gradle.kts` files under `PagmoNet4j/`). It also requires a `read:packages` token even for
  public packages, which the READMEs already call out as friction. Maven Central renders the POM
  description properly and needs no auth for public reads, so it would fix both — but it needs a
  Sonatype Central Publisher account and GPG-signed artifacts, so it's a real setup lift, not a
  quick fix. Not worth doing in the final push to 1.0.
