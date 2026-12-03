# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel registrar plugin for CentralNic Reseller, published by Innovayse. The plugin contract is the
`Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move the pin deliberately,
with a `CHANGELOG.md` entry, and move `minHostVersion` with it (see the manifest below).

## Layout

```
src/Innovayse.Hostpanel.Plugins.CentralNic/
  plugin.json                  the manifest the host reads
  assets/icon.png              the brand's official square app icon, named by "icon" in the manifest
  Domain/                      pure rules and value types, with no HTTP: names, the connection, results, DNS lines,
                               dates and amounts, the command names
    Enums/                     the enums, with explicit values
  Application/                 the entry point (CentralNicRegistrarPlugin) and the operations it hands the work to
    Interfaces/                ports: the commands the plugin sends, as ICentralNicApi
  Infrastructure/              everything that touches the outside world: the HTTP layer, the reply parser, the client
    Configuration/             parameter names, property names and return codes
    Mapping/                   replies to Domain types, contacts to parameters, a return code to a failure
tests/Innovayse.Hostpanel.Plugins.CentralNic.Tests/   mirrors src/, plus Architecture/ and Support/
design/                        the SVG sources of the cover and the screenshots, and the logo they use
screenshots/                   the marketplace pictures, 1600 by 1000 WebP
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the
host creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is the plugin id: lower case, digits and single hyphens, never changed after release.
- `author` is `Innovayse`. `type` is `Registrar`. `capabilities` lists `registrarOperations`, `registrarDnsManagement`
  and `registrarEmailForwarding` and nothing else: the HTTP API has no WHOIS lookup of an arbitrary name, so
  `IRegistrarWhoisPlugin` is not implemented and the plugin never answers an operation it cannot do.
- `minHostVersion` is the first host release that ships the pinned SDK, read from the SDK's
  `PluginSdkHostReleases` table: SDK 3.19.0 is first shipped by host 0.12.0. It is a host version, never an SDK
  version. `sdkPackageVersion` names the pinned package (3.19.0); the SDK build stamps it. `PluginManifestTests` pins
  both.
- `entryPoint` is the full name of the plugin class and must be updated if the class moves.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.
- `settings` hold the login and the password as secrets and the OT&E switch; the host maps them to the
  `RegistrarConnection` it hands over, and the plugin reads nothing else (the status check reads the same keys).

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`: the host already
  loads it.
- **Reach CentralNic only through `IPanelTransport`.** The plugin never creates its own `HttpClient`.
- **The live system and the OT&E test system never mix.** `CentralNicConnection.TryCreate` is the one place that picks
  the address; a connection whose test mode and address disagree is refused and nothing is sent.
- **Credentials travel in the POST body only**, never in an address.
- **Never log or report a password, an authorization code, a contact or a reply body.** A refusal is logged with the
  command and the return code only.
- **Refusals, missing domains and unsupported operations are outcomes**, never exceptions. Throw only when the result is
  unknown (a temporary return code, HTTP 429 or 5xx, a deadline, an answer that is not a reply block), so the host
  retries.
- **Every change reads the registrar first**, so a repeat is answered `AlreadyApplied`; a registration and a transfer
  look at what the account holds before they order, because the API has no idempotency key; a renewal is guarded by
  `CurrentExpiresAt` and the `expiration` year.
- **No external product names, internal system names or real account data** in code, comments, fixtures or
  documentation.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed
   `## [X.Y.Z]` with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release`
   environment, signs the package and uploads it to the plugin marketplace.
