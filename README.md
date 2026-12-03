# Hostpanel CentralNic Reseller plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A domain registrar plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that sells and manages domains through
the CentralNic Reseller (formerly RRPproxy) HTTP API. It is owned and published by Innovayse. It is an external plugin:
a separate .NET class library that references only the published `Hostpanel.Sdk` package. It is not part of the host.

- Plugin id: `centralnic-reseller`, type `Registrar`, capabilities `registrarOperations`, `registrarDnsManagement` and
  `registrarEmailForwarding`, manifest version 2. It needs a host
  from 0.12.0, the first one that ships the SDK this plugin is built on.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

> **Test status.** This version has been tested only against the fake API of its unit tests. It has **not yet been run
> against the CentralNic Reseller OT&E test system.** Run the checks under "Assumptions to verify in OT&E" before the
> first live order, and record the result here.

## Settings

| Setting | Type | What it is |
|---|---|---|
| API login (`api_login`) | secret | The account login, or `account:user` for a sub-user. |
| API password (`api_password`) | secret | The API password of that login. OT&E has its own password, set in the control panel. |
| Test mode (`test_mode`) | boolean | Off: the live system. On: the OT&E test system, which bills nothing. |

Both credentials are `secret` settings: the host stores them encrypted and never shows them again. The plugin sends
them only in the form body of an HTTPS POST, never in an address, and never writes them to a log line, an error message
or a result. With the test mode on, the plugin calls only `api-ote.rrpproxy.net` with `s_opmode=OTE`; with it off, only
`api.rrpproxy.net`. A saved API address of the other system is refused and nothing is sent.

If the account restricts API access by IP address (return code 535), add the address of the Hostpanel server in the
CentralNic Reseller control panel; the connection test then reports an authentication failure until it is allowed.

## What it does

The reference of a domain is its name, in ASCII and lower case. Every command is one documented API command
(kb.centralnicreseller.com/api/api-command/).

| Operation | Commands | Notes |
|---|---|---|
| Availability | `CheckDomain` | 210 available, 211 registered; a premium `X-FEE-CLASS` with its amount is passed on. |
| TLD prices | `QueryZoneList` | Active zones only. One year: register = `SETUP` + `ANNUAL`, renew = `ANNUAL`, transfer = `TRANSFER`. |
| Register | `StatusDomain`, `AddContact`, `AddDomain` | Two to thirteen nameservers; contact handles for the four roles. |
| Transfer in | `StatusDomain`, `StatusDomainTransfer`, `AddContact`, `TransferDomain action=REQUEST` | Answered as an order that needs polling. |
| Cancel transfer | `StatusDomainTransfer`, `TransferDomain action=CANCEL` | A repeat of a cancel sent here is `AlreadyApplied`; otherwise no pending transfer is not found. |
| Renew | `StatusDomain`, `RenewDomain` | `expiration` carries the current expiry year. |
| Order check | `StatusDomain`, `StatusDomainTransfer` | Polling while the domain is not `ACTIVE` or a transfer is pending. |
| Nameservers | `ModifyDomain nameserver0..12` | The same set in any order is applied already. |
| Registrar lock | `ModifyDomain transferlock` | Read from `TRANSFER_LOCK`. |
| Auto renew | `SetDomainRenewalMode` | `AUTORENEW` or `AUTOEXPIRE`. |
| EPP code | `StatusDomain`, `SetAuthCode` | The code is set when the domain has none. Codes expire 30 days after creation. |
| Outgoing transfer | `ModifyDomain transferlock=0`, `SetAuthCode` | Unlocks and makes sure a code exists. |
| Contacts | `StatusContact`, `AddContact`, `ModifyDomain` | New handles, then the domain points at them. |
| DNS records | `QueryDNSZoneRRList`, `AddDNSZone`, `ModifyDNSZone` | KeyDNS zone; a removal sends back the exact line the API wrote. |
| DNS switch | `StatusDNSZone`, `AddDNSZone`, `DeleteDNSZone` | Off deletes the zone and every record in it. Nameservers are not changed. |
| Mail forwarding rules | `QueryMailFwdList WIDE=1`, `AddMailFwd`, `DeleteMailFwd` | A mailbox name is completed with the domain. |
| Connection test | `QueryDomainList limit=1` | Answers the number of domains. |

### Not offered, and why

- **WHOIS lookup** (`registrarWhois`): the official command list has no command that looks up the WHOIS record of an
  arbitrary name; `StatusDomain` reads only domains the account holds. The interface is not implemented.
- **WHOIS privacy switch**: the `ModifyDomain` page documents no privacy parameter (only `x-whois-url`, `x-whois-rsp`
  and `x-whois-banner0..2`). The plugin answers `NotSupported` instead of sending an undocumented parameter, and a
  registration does not order privacy.
- **E-mail forwarding switch**: the API has forwarding rules only, no switch per domain, so the switch answers
  `NotSupported`.
- **Prices for more than one year**: `QueryZoneList` states one-year fees; the plugin does not guess multi-year prices.
- **Idempotency key**: AddDomain, TransferDomain and RenewDomain have none (the `CLTRID` of the DNS and mail commands is
  a trace id that "must be changed with every request"). See the next section.

### Refusals and the answers that throw

A documented 5xx code is a refusal: 545 not found, 546 insufficient funds, 530 / 531 / 535 access denied, 554 domain
unavailable, 536 transfer already pending, 541 and the other value errors per operation (an invalid EPP code for a
transfer, an invalid record for DNS). The description text is never read or shown. A temporary code (420 to 423, 520,
521), HTTP 429 or 5xx, a missed deadline (60 seconds per call) and a lost connection throw, so the host keeps the order
pending and retries; an order is never reported as done unless the API said so. A syntax error code (500, 501, 503,
507 to 509) or an answer without a reply block throws as an answer the plugin does not understand.

## How a repeat stays safe

The API has no idempotency key and the host passes no order reference, so every order reads the account first:

- **Register**: `StatusDomain` first; a domain the account holds is the earlier attempt and is answered
  `AlreadyApplied`. A registration refused with 554 is read again, so a registration whose answer was lost is found.
- **Transfer**: a domain the account holds, or a pending transfer (`StatusDomainTransfer`, or 536), is
  `AlreadyApplied`.
- **Cancel transfer**: `StatusDomainTransfer` reports only a pending transfer, and the API documents no command that
  reads a cancelled one. Before `TransferDomain action=CANCEL` is sent, the plugin writes a marker to its own
  `IPluginStore` (taken in the constructor, plugin wide), keyed by a SHA-256 digest of the login, the domain and the
  host's order reference (`RegistrarRef`), so no name or login is stored. A repeat that finds no pending transfer and
  a marker answers `AlreadyApplied`; without a marker it stays `NotFound`. A cancel the API refuses removes the
  marker. The marker lasts 30 days (`PluginStoreLimits.MaxTimeToLive`): an `IPluginStoreAdvanced` store expires it,
  a plain store is aged on the plugin's clock and removed when read old. A full store throws, so the cancel is not
  sent and the host retries.
- **Renew**: the expiry the API holds is compared with the expiry the host held before the first attempt, and
  `RenewDomain` carries the current expiry year, which the API checks (555 already renewed).
- **Settings, DNS and forwarding**: each reads the current state first and answers a state already reached as
  `AlreadyApplied`.

## Assumptions to verify in OT&E

The official pages were read for every command the plugin sends. These points are not stated by the documentation and
must be checked against the OT&E system before the first live order:

1. **POST form body.** The documentation shows the parameters in the query of a URL; the plugin sends the same
   parameters as an `application/x-www-form-urlencoded` POST body so the password never appears in an address.
2. **Property names.** The plugin reads `STATUS`, `REGISTRATION_EXPIRATION_DATE`, `CREATED_DATE`, `TRANSFER_LOCK`,
   `RENEWALMODE`, `AUTH`, `NAMESERVER` and `OWNER_CONTACT` of `StatusDomain` as the command page lists them, without
   regard to case.
3. **Date format.** Dates are typed only "(DATE)". The plugin accepts `YYYY-MM-DDTHH:MM:SS`,
   `YYYY-MM-DD HH:MM:SS` and `YYYY-MM-DD HH:MM:SS.f`, read as UTC.
4. **Missing objects.** The plugin treats 545 as "the account does not hold this" for `StatusDomain`,
   `StatusDomainTransfer`, `StatusDNSZone`, `QueryDNSZoneRRList` and `DeleteMailFwd`; the command pages do not name the
   code.
5. **AddContact.** The new handle is read from `property[CONTACT][0]`, which the page does not show; `organization`,
   `street1` and `state` are sent when present although only `ModifyContact` lists them.
6. **SetAuthCode** with `action=SET` and no `auth` answers a generated code in `property[AUTH][0]`.
7. **TransferDomain `action=CANCEL`** cancels a pending transfer; the value is listed without a description. After
   the cancel, `StatusDomainTransfer` is assumed to answer 545 (no transfer) rather than a cancelled status; the
   command page lists `TRANSFERSTATUS` and `TRANSFERLOG` but no status values. If it does report a cancelled
   transfer, that read can replace the store marker.
8. **QueryDNSZoneRRList** answers each record in `property[RR][n]` in the documented input form
   `name [TTL] IN TYPE rdata`.
9. **QueryMailFwdList / AddMailFwd** use full addresses in `FROM`.
10. **QueryZoneList** answers `ACTIVE = 1` for the zones the account sells, and the fees per year.

## Development

Build and test inside the house development container, with the repository's `.editorconfig` in the build; warnings
are errors:

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

The tests never touch a network: `FakeCentralNicServer` keeps the state of one account behind an in-process handler and
answers reply blocks in the documented shape.

## Brand assets

The CentralNic Reseller name and logo belong to their owner and are used here only to identify the integration. The logo and the
square app icon are the files the vendor serves from its own website https://www.centralnicreseller.com/, taken unaltered:

- https://www.centralnicreseller.com/wp-content/themes/team-internet/media/dist/img/global/logo.svg (the logo, kept unaltered as `design/centralnic-logo.svg`)
- https://www.centralnicreseller.com/wp-content/themes/team-internet/media/dist/img/favicon/apple-touch-icon.png (the square app icon, kept unaltered as `assets/icon.png`)

- `src/Innovayse.Hostpanel.Plugins.CentralNic/assets/icon.png` is the official square app icon.
- The cover and the screenshots in `screenshots/` are mock-ups of this plugin's own Hostpanel screens, drawn in the
  editable SVG sources in `design/` and rendered to 1600 by 1000 WebP. They show the official logo in the header and are
  not copies of the vendor's site.

