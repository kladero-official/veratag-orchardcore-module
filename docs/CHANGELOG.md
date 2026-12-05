# Changelog

All notable changes to the vera[tag] Orchard Core module are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org/).

## [1.0.0] - 2026-12-05

Initial release of the vera[tag] module for Orchard Core.

### Added

- A **vera[tag]** menu in the Orchard Core admin, with General, Content, Synchronization and Settings pages.
- Domain verification through a verification file served by the module.
- Pull synchronization when the API key is saved, on request, and every 45 minutes through an Orchard Core background task.
- Optional authenticated push synchronization.
- Language-aware disclosures on public pages, following either the site language or the visitor's preferred language, with a configured fallback.
- Render scripts cached in the tenant's application data and served from your own site.
- An **Extension setup** checklist for the public site URL, background synchronization, renderer storage and, while push is enabled, push endpoint access.
- Removal of the connection, which deletes the locally stored disclosures, credentials, settings and render scripts.
- Encrypted storage of the API key and the push credential.
- Separate data and configuration for each tenant.

It requires Orchard Core 3.0.1 and .NET 10, and is distributed as the NuGet package `Kladero.VeraTag.OrchardCore`.
