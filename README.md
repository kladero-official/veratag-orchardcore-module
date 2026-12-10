<div align="center">
  <a href="https://vera-tag.com">
    <img src="docs/images/vera-tag-wordmark.svg" alt="vera[tag]" width="250">
  </a>

  <h1>AI content disclosures, seamlessly connected to Orchard Core.</h1>

  <p>
    The official <strong>vera[tag] module for Orchard Core</strong> by <strong>Kladero GmbH</strong>.<br>
    Synchronize disclosure data from vera[tag], manage your integration in the Orchard Core admin,
    and deliver language-aware AI content disclosures to your visitors.
  </p>

  <p>
    <a href="https://vera-tag.com"><strong>Explore vera[tag]</strong></a>
    &nbsp;·&nbsp;
    <a href="#getting-started"><strong>Get started</strong></a>
    &nbsp;·&nbsp;
    <a href="#build-from-source"><strong>Build from source</strong></a>
    &nbsp;·&nbsp;
    <a href="#how-it-works"><strong>How it works</strong></a>
  </p>

  <p>
    <img alt="Release 1.0.0" src="https://img.shields.io/badge/release-1.0.0-0066FF?style=flat-square">
    <img alt="Orchard Core 3.0.1" src="https://img.shields.io/badge/Orchard%20Core-3.0.1-41B670?style=flat-square">
    <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white">
    <img alt="License GPL version 2 or later" src="https://img.shields.io/badge/license-GPLv2%2B-002255?style=flat-square">
    <img alt="Source available" src="https://img.shields.io/badge/source-available-10B981?style=flat-square">
  </p>
</div>

![vera[tag] for Orchard Core — product overview](docs/images/veratag-orchard-core-banner.png)

> **Disclosure data belongs in one place.** Manage your AI content disclosures in the vera[tag] platform; let the Orchard Core module take care of synchronization and delivery on your site.

---

## At a glance

| Capability | Description |
| :-- | :-- |
| **Centralized disclosure management** | Connect an Orchard Core tenant to its corresponding vera[tag] channel. |
| **Automatic synchronization** | Fetch current disclosure data every 45 minutes through an Orchard Core background task. No cron setup is needed. |
| **Optional push updates** | Receive authenticated changes from vera[tag] without waiting for the next scheduled pull. |
| **Language-aware delivery** | Use the page's language or the visitor's preferred languages, according to the configured mode and available disclosure translations. |
| **Content visibility** | Review synchronized content, disclosure-related issues and render-script status. |
| **Integrated administration** | A **vera[tag]** menu in the Orchard Core admin with its own pages and a setup checklist. |

### Explore the admin experience

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/orchard-core-general.png" alt="vera[tag] General page showing the channel and connection overview" width="100%"><br>
      <strong>01 — General</strong><br>
      <sub>Connection overview, channel information, and synchronization status.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/orchard-core-content.png" alt="vera[tag] Content page with synchronized content and disclosure information" width="100%"><br>
      <strong>02 — Content</strong><br>
      <sub>Content overview, disclosure status, and render-script information.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/orchard-core-synchronization.png" alt="vera[tag] Synchronization page showing pull and push activity" width="100%"><br>
      <strong>03 — Synchronization</strong><br>
      <sub>Latest pull and push activity, with status and diagnostics.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/orchard-core-settings.png" alt="vera[tag] Settings page with module configuration" width="100%"><br>
      <strong>04 — Settings</strong><br>
      <sub>API connection, domain verification, optional push, language preferences, and setup status.</sub>
    </td>
  </tr>
</table>

---

## Getting started

### Requirements

| For an Orchard Core installation | Requirement |
| :-- | :-- |
| **Orchard Core** | **3.0.1** |
| **.NET** | **10** |
| **Server** | A working HTTPS site, outbound HTTPS, a continuously running application, and persistent storage |
| **Tenant** | Its own public HTTPS origin; tenants with a URL prefix are not supported |
| **Admin account** | The **Administrator** role, or a role with the *Manage vera[tag]* permission |
| **vera[tag]** | A vera[tag] account, an Orchard Core-enabled channel, and an API key |
| **Channel verification** | Follow the domain-verification instructions in the vera[tag] platform |

An installed site does not need Node.js.

### 1. Install the module

The release ZIP `veratag-orchardcore-module-1.0.0.zip` from the [GitHub releases page](https://github.com/kladero-official/veratag-orchardcore-module/releases) contains the NuGet package in `artifacts/`. The package includes the admin files.

1. Extract the ZIP to a folder that stays available to your builds, for example `packages/veratag/` next to your web project.
2. Register `artifacts/` as a package source and add the package, from your web project directory:

   ```bash
   dotnet nuget add source /absolute/path/to/packages/veratag/artifacts --name veratag
   dotnet add package Kladero.VeraTag.OrchardCore --version 1.0.0
   ```

3. Build, publish and restart your site as usual.
4. In the Orchard Core admin, enable **vera[tag]** under **Configuration → Features**.

Install the package into your application. The release ZIP cannot be uploaded through the admin.

### 2. Prepare the server (one-time)

| Step | Automatic? | What to do |
| :-- | :-- | :-- |
| Database schema | **When the feature is enabled** | Nothing. |
| Scheduled synchronization | **Automatic** | Keep the application running with Orchard Core background tasks enabled. |
| Public site URL | **Manual** | Set the **Base URL** in Orchard Core's site settings to the tenant's public HTTPS origin. |
| Renderer storage | **Manual** | The application needs write access to the tenant's folder under `App_Data/`. |
| Persistent storage | **Manual** | Keep `App_Data/` and the data-protection keys across deployments. |
| `Authorization` header for push | **Manual** | Only needed for push. See [step 4](#4-choose-your-synchronization-setup). |
| Page caching | **Manual** | Do not serve disclosed pages from a proxy or CDN cache that ignores updates or the visitor's language. |

**Data-protection keys.** The module stores credentials encrypted with the ASP.NET Core data-protection keys of your site. If those keys are lost, the stored credentials cannot be read again. Persist them across restarts and deployments, and share them between instances. The module cannot detect this from inside the application.

**Continuous hosting.** The background task runs inside your application. Configure your host so that the application is not shut down when idle, for example with **Always On** or the equivalent setting of your platform.

### 3. Connect your vera[tag] channel

1. Open **vera[tag] → Settings** in the Orchard Core admin.
2. Follow the connection instructions in the [vera[tag] platform](https://vera-tag.com) to obtain the API key for your channel.
3. Complete domain verification: configure the verification file as instructed by the platform. The module serves it at `/.well-known/veratag-verify-{token}.txt`.
4. Save the API key. Saving a changed key starts the first pull synchronization.
5. Check **General** or **Synchronization** to confirm that the first pull succeeded.

The **Extension setup** panel in **Settings** reports the current state:

| Check | Turns to *Done* when |
| :-- | :-- |
| **Public site URL** | The tenant's Base URL is a public HTTPS origin and the tenant has no URL prefix. |
| **Background synchronization** | The background task ran within the last two minutes. Allow about a minute after a restart. |
| **Persistent renderer storage** | The module can write to its renderer storage. **Check setup** creates the directory. |
| **Push endpoint access** | A push has been received and applied. This check is listed only while push is enabled. |

### 4. Choose your synchronization setup

**Pull synchronization is the standard connection mechanism.** It runs when you save the API key, when you start it manually in the admin, and every 45 minutes while the application is running.

For more immediate updates, you can **optionally configure push synchronization** under **Settings**. The module generates the push credential and registers your receiving address with the platform. The address, `/veratag/v1/push-api/receive`, must use HTTPS, be reachable from the platform, and not redirect to a sign-in page.

<details>
<summary><strong>Push returns 401 Unauthorized? The <code>Authorization</code> header must reach the application</strong></summary>

The platform authenticates each push with `Authorization: Bearer <secret>`. Make sure that reverse proxies, firewalls and CDNs in front of your site pass this header on unchanged and never cache push responses.

Behind a proxy that terminates HTTPS, configure forwarded headers for a proxy you trust, so that your site knows its public `https` address.

</details>

### 5. Configure disclosure language

After the first successful synchronization, **Settings** offers the visitor disclosure language:

- **Site-preferred:** Use the language of the current page.
- **Visitor-preferred:** Follow the languages of the visitor's browser.

In both cases the configured fallback language is used when no suitable translation is available. A disclosure is shown only when its texts are complete in the selected language.

### 6. Review the result

Use the **Content** page to review synchronized content and disclosure state. On your site, the module supplies the disclosure data registered for a page's address, and the vera[tag] render script draws the disclosures for visitors.

![Example of a vera[tag] disclosure displayed on an Orchard Core site](docs/images/orchard-core-frontend.png)

If nothing appears, check on the **Content** page that the page URL matches, including `https` and the host name, and that the render script was fetched successfully. In the page source, look for the `application/json` element with the id `disclosure-data` in `<head>` and the render script before `</body>`.

---

## How it works

The module connects your tenant to the matching vera[tag] channel. Disclosure information is managed in the vera[tag] platform, synchronized into Orchard Core, and used to render the relevant disclosures for visitors.

```mermaid
flowchart TD
    A["vera[tag] platform<br/>Channel & disclosure configuration"]
    B["Scheduled pull<br/>Orchard Core → vera[tag]"]
    C["Optional authenticated push<br/>vera[tag] → Orchard Core"]
    D["Orchard Core module<br/>Disclosure records per tenant"]
    E["Page request<br/>Match address & language"]
    F["Frontend renderer<br/>Visitor-facing disclosures"]

    A --> B
    A --> C
    B --> D
    C --> D
    D --> E
    E --> F

    classDef platform fill:#002255,color:#fff,stroke:#002255;
    classDef process fill:#F0F6FF,color:#002255,stroke:#99C2FF;
    classDef output fill:#0066FF,color:#fff,stroke:#0066FF;
    class A platform;
    class B,C,D,E process;
    class F output;
```

**Behind the scenes:**

1. **Connect** — An administrator configures domain verification and saves the channel API key.
2. **Synchronize** — A background task fetches disclosure data when it is due; an optional authenticated push endpoint accepts platform-originated changes.
3. **Store** — The module keeps disclosure and synchronization records in the tenant's database and its render scripts in the tenant's application data.
4. **Resolve** — The module's middleware selects the disclosure data for the page address and determines the language according to the configured mode.
5. **Render** — It adds the disclosure data to `<head>` and, before `</body>`, the render script, which is served from your own site.

Only successful, uncompressed HTML responses to `GET` requests with matching disclosures are changed; admin requests are left alone. Changed pages are sent with `Cache-Control: private, no-store`.

**Removing the connection** under **Settings** asks the platform to remove the push configuration, then deletes the locally stored disclosures, credentials, settings and render scripts. If the platform cannot confirm the removal, the admin tells you. Remove the connection **before** you uninstall the module.

For further implementation detail, inspect [`src/dotnet/Kladero.VeraTag.OrchardCore/Synchronization/`](src/dotnet/Kladero.VeraTag.OrchardCore/Synchronization/) and [`Frontend/`](src/dotnet/Kladero.VeraTag.OrchardCore/Frontend/).

---

## Built for transparency

This repository contains the **readable C# implementation**, the **React/TypeScript admin UI source**, the **prebuilt NuGet package**, the **public release builder**, and **version-locked npm and NuGet dependency graphs**.

| What you can inspect | Where |
| :-- | :-- |
| Admin controllers, permissions and setup checks | [`Admin/`](src/dotnet/Kladero.VeraTag.OrchardCore/Admin/) |
| Synchronization, push receiver and background task | [`Synchronization/`](src/dotnet/Kladero.VeraTag.OrchardCore/Synchronization/) |
| Page output, verification file and render scripts | [`Frontend/`](src/dotnet/Kladero.VeraTag.OrchardCore/Frontend/) |
| Persistence, migrations and credential protection | [`Persistence/`](src/dotnet/Kladero.VeraTag.OrchardCore/Persistence/) |
| Communication with vera[tag] and payload decoding | [`Backend/`](src/dotnet/Kladero.VeraTag.OrchardCore/Backend/) · [`Core/`](src/dotnet/Kladero.VeraTag.OrchardCore/Core/) |
| React admin UI and styles | [`src/ui/admin/`](src/ui/admin/) |
| Prebuilt NuGet package | [`artifacts/`](artifacts/) |
| Public release builder | [`scripts/build-zip-release.mjs`](scripts/build-zip-release.mjs) |
| Third-party dependencies and licenses | [`package-lock.json`](package-lock.json) · [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) |

### Security and service boundaries

- The module communicates with the vera[tag] backend over **HTTPS**, only with the fixed service addresses built into the release, and does not follow redirects.
- The API key and the push credential are stored **encrypted** with the data-protection keys of your site, separately for each tenant.
- Administration requests require a signed-in user with the module's permission, and changes are protected against cross-site request forgery. The push receiver uses a separate credential check and an explicit enable switch.
- The module can serve a **publicly reachable verification file** so the platform can verify continued site control.
- Render scripts are cached in the tenant's application data, outside the public web root, and are served from your own site.
- An active connection requires the external vera[tag] service. It is **not** a standalone disclosure-management platform.

> **Handling credentials:** Never put real API keys, push secrets, verification tokens, or personal information in screenshots, GitHub issues, pull requests, or example configuration files.

Before deploying, also review the applicable vera[tag] service terms and privacy documentation provided by Kladero GmbH.

---

## Build from source

Want to verify the public source or create your own release ZIP? The repository includes everything needed for the **public release build**.

### Prerequisites

- **Node.js 22.13 or newer within version 22, or Node.js 24 or newer**, with npm
- **Docker**, running Linux containers
- An internet connection for the initial npm, NuGet and container image downloads

You don't need a local .NET SDK: the build compiles the C# source in a container with the SDK declared in `global.json`.

### Build commands

```bash
# Install the exact dependencies from package-lock.json
npm ci

# Optional: lint the React/TypeScript admin UI
npm run lint:ui

# Compile the admin UI and the module, and create the release ZIP
npm run zip:release
```

**Output**

```text
dist/
└── veratag-orchardcore-module-<version>.zip
```

<details>
<summary><strong>What's inside the generated ZIP?</strong></summary>

```text
artifacts/
└── Kladero.VeraTag.OrchardCore.<version>.nupkg   # Add this to your site; carries the documents below too
LICENSE
TRADEMARKS.md
THIRD_PARTY_NOTICES.txt
```

</details>

<details>
<summary><strong>How reproducible is the release build?</strong></summary>

- `npm ci` and the NuGet lock file pin the dependency versions.
- The container pins the .NET SDK and Node.js versions.
- The Node.js ZIP writer uses a fixed entry order and fixed timestamps, and rewrites the NuGet package the same way.

</details>

### Repository map

```text
.
├── artifacts/                                  # Prebuilt NuGet package
├── assets/                                     # Brand assets, icons, fonts and compiled admin UI
├── docs/                                       # Changelog and README images
├── scripts/                                    # Public release builder and its container
├── src/
│   ├── dotnet/Kladero.VeraTag.OrchardCore/     # Module implementation (C#)
│   └── ui/admin/                               # React + TypeScript + Vite
├── global.json                                 # .NET SDK version
├── package.json                                # Build scripts and module version
├── package-lock.json                           # Locked npm dependency graph
├── LICENSE
├── TRADEMARKS.md
└── THIRD_PARTY_NOTICES.txt
```

---

## FAQ

<details>
<summary><strong>Is a vera[tag] account required?</strong></summary>

Yes. The module connects an Orchard Core tenant to a channel on the external vera[tag] platform. You need the relevant channel and API key to synchronize disclosures.

</details>

<details>
<summary><strong>Do I need to enable push synchronization?</strong></summary>

No. Pull synchronization runs independently. Push synchronization is an optional mechanism for receiving platform changes more directly.

</details>

<details>
<summary><strong>Do disclosures update automatically?</strong></summary>

Yes. The module pulls the disclosures every 45 minutes while your application is running. Push updates arrive between pulls, once push is enabled and configured.

</details>

<details>
<summary><strong>Why are some disclosures not shown?</strong></summary>

A disclosure appears only when it is mapped to the current page address, has a usable configuration and render script, and the fallback language is available. Responses that are already compressed when they reach the module are not changed. The **Content** page shows the state of each item.

</details>

<details>
<summary><strong>Does the module change my content?</strong></summary>

No. It adds disclosure data and the render script to the delivered HTML; your content, templates and themes are not modified.

</details>

<details>
<summary><strong>Does my server need Node.js?</strong></summary>

No. The admin files ship already compiled, and the module is installed through NuGet. Node.js is only needed to rebuild the public release.

</details>

<details>
<summary><strong>What happens if my module version is no longer supported?</strong></summary>

The admin UI checks compatibility with the vera[tag] backend. When the backend reports an unsupported version, the module shows an update-required screen instead of the normal pages.

</details>

---

## Contributing and reporting issues

Source transparency is an important part of vera[tag]. You can inspect the implementation, reproduce the release build, and use this repository to discuss code-level issues or potential improvements. Please [open an issue](https://github.com/kladero-official/veratag-orchardcore-module/issues) for bug reports. See [`docs/CHANGELOG.md`](docs/CHANGELOG.md) for release notes.

For a useful report, include your Orchard Core and .NET versions, the vera[tag] module version, the affected screen or feature, and steps to reproduce the problem. **Redact all credentials and personal data.**

**Security issues:** Please report suspected vulnerabilities privately to Kladero GmbH through the [official company website](https://kladero.com), rather than publicly disclosing exploit details in an issue.

## Licensing and trademarks

The module is published under the **GNU General Public License, version 2 or later**. See [`LICENSE`](LICENSE) for the complete license text. Orchard Core itself is a separate product with its own license.

Additional details:

- [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) lists relevant third-party components and their licenses.
- [`TRADEMARKS.md`](TRADEMARKS.md) explains the trademark and branding status of **vera[tag]** and **Kladero**.
- The module is an integration with the separately operated vera[tag] service. Publishing the module source does not mean that the service itself is part of this repository.

---

<div align="center">
  <img src="docs/images/vera-tag-wordmark.svg" alt="vera[tag]" width="155">
  <p><strong>Content transparency, connected.</strong></p>
  <p>
    Developed and maintained by <a href="https://kladero.com"><strong>Kladero GmbH</strong></a>.<br>
    <a href="https://vera-tag.com">vera-tag.com</a>
  </p>
</div>
