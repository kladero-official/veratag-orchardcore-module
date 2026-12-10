# vera[tag] for Orchard Core

![vera[tag] for Orchard Core](https://raw.githubusercontent.com/kladero-official/veratag-orchardcore-module/main/docs/images/veratag-orchard-core-banner.png)

The official **vera[tag] module for Orchard Core** by **Kladero GmbH**. It synchronizes disclosure data from the [vera[tag] platform](https://vera-tag.com), adds a **vera[tag]** menu to the Orchard Core admin, and delivers language-aware AI content disclosures to your visitors.

## Features

- Pull synchronization when the API key is saved, on request, and every 45 minutes through an Orchard Core background task.
- Optional authenticated push synchronization.
- Language-aware disclosures, following the page language or the visitor's browser languages, with a configured fallback.
- Render scripts cached locally and served from your own site.
- Admin pages for the connection, synchronized content, synchronization status and settings.

## Requirements

- Orchard Core 3.0.1 and .NET 10
- A working HTTPS site, outbound HTTPS, persistent storage and a continuously running application
- A tenant with its own public HTTPS origin; tenants with a URL prefix are not supported
- The **Administrator** role, or a role with the *Manage vera[tag]* permission
- A vera[tag] account, an Orchard Core-enabled channel and its API key

## Installation

From your web project directory:

```bash
dotnet add package Kladero.VeraTag.OrchardCore
```

Then build and restart your site, and enable **vera[tag]** under **Configuration → Features** in the Orchard Core admin.

## Setup

1. Set the **Base URL** in Orchard Core's site settings to the tenant's public HTTPS origin.
2. Give the application write access to the tenant's folder under `App_Data/`, and keep `App_Data/` and your ASP.NET Core data-protection keys across deployments. Stored credentials cannot be read without those keys.
3. Open **vera[tag] → Settings** in the admin.
4. Complete domain verification, as described by the vera[tag] platform.
5. Save the API key of your channel. This starts the first synchronization.
6. Optionally enable push synchronization. Proxies in front of your site must pass the `Authorization` header on unchanged.

Before you uninstall the module, use **Remove connection** under **Settings**: removing the NuGet package alone keeps its stored data.

## Links

- [Documentation and source](https://github.com/kladero-official/veratag-orchardcore-module)
- [Changelog](https://github.com/kladero-official/veratag-orchardcore-module/blob/main/docs/CHANGELOG.md)
- [Report an issue](https://github.com/kladero-official/veratag-orchardcore-module/issues)

Please report suspected security vulnerabilities privately through [kladero.com](https://kladero.com), and never include API keys or other credentials in public reports.

## License

GPL-2.0-or-later. The package contains the files `LICENSE`, `TRADEMARKS.md` and `THIRD_PARTY_NOTICES.txt`.
