# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.1] - 2026-12-03

### Fixed

- The documentation, support and repository links point to the plugin's real repository
  (`innovayse/hostpanel-centralnic-reseller`); they led to a repository that does not exist.

## [1.0.0] - Unreleased

### Added

- The CentralNic Reseller registrar plugin on `Hostpanel.Sdk` 3.19.0, for host 0.12.0 or later (`minHostVersion`, the
  first host release that ships the structured contact phone `RegistrarContact.PhoneNumber` the plugin reads): availability, the one-year TLD price list, registration, transfer in and its cancellation, renewal, nameservers, the registrar lock, auto renewal, the EPP code, the outgoing transfer, contacts, DNS records and the DNS zone switch of KeyDNS, e-mail forwarding rules and the connection test, on the live or the OT&E system.
- Every order reads the account first, so a retry after a lost answer never registers, transfers or renews twice.
- A repeated transfer cancel answers `AlreadyApplied`, as `RegistrarContract.AssertCancelTransferIsIdempotentAsync`
  asks: the plugin now takes `IPluginStore` in its constructor and records a 30-day marker, keyed by a digest of the
  login, the domain and the order reference, before it sends `TransferDomain action=CANCEL`, because the API reads
  no cancelled transfer.
- WHOIS lookup, the WHOIS privacy switch and the e-mail forwarding switch are not offered: the API documents no command or parameter for them.
