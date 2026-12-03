# NewLife.Cube (魔方) - maak van een databasetabel een werkend beheersysteem

![GitHub top language](https://img.shields.io/github/languages/top/NewLifeX/NewLife.Cube?logo=github)
![GitHub License](https://img.shields.io/github/license/NewLifeX/NewLife.Cube?logo=github)
![NuGet Downloads](https://img.shields.io/nuget/dt/NewLife.Cube?label=NewLife.Cube&logo=nuget)
![NuGet](https://img.shields.io/nuget/v/NewLife.Cube?label=NewLife.Cube&logo=nuget)
![NuGet prerelease](https://img.shields.io/nuget/vpre/NewLife.Cube?label=dev%20nuget&logo=nuget)
![NuGet Downloads (Cube.Core)](https://img.shields.io/nuget/dt/NewLife.Cube.Core?label=NewLife.Cube.Core&logo=nuget)
![NuGet (Cube.Core)](https://img.shields.io/nuget/v/NewLife.Cube.Core?label=NewLife.Cube.Core&logo=nuget)
[![test](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/test.yml/badge.svg?branch=master)](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/test.yml)
[![AOT](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/aot.yml/badge.svg?branch=master)](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/aot.yml)
<!-- metrics:start -->
[![AOT smoke](https://img.shields.io/badge/AOT%20smoke-21%2F21-brightgreen?logo=dotnet)](Doc/AOT兼容性分析.md)
[![TFM](https://img.shields.io/badge/TFM-6%20%28net6.0%20%E2%86%92%20net11.0%29-512BD4?logo=dotnet)](https://www.nuget.org/packages/NewLife.Cube)
[![locales](https://img.shields.io/badge/locales-31-2ea44f?logo=dotnet)](Doc/多语言本地化.md)
<!-- metrics:end -->
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20x86%20%7C%20arm64%20%7C%20arm%20%7C%20loongarch64%20%7C%20riscv64%20%7C%20s390x-orange)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/NewLife.Cube?logo=github)](https://github.com/NewLifeX/NewLife.Cube/graphs/contributors)

<!-- lang:start -->
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ Deze vertaling kan achterlopen; het [English README](README.md) is de bron van waarheid.

**NewLife.Cube is een .NET-webframework dat een databasetabel omzet in een werkend beheersysteem.** Je geeft het een entiteitsklasse (of wijst het op een tabel); je krijgt aanmelding, gebruikers, rollen, menu's, rechten per actie, lijst-, detail-, toevoeg-, wijzig- en verwijderschermen, zoeken, exporteren, grafieken, auditlogboeken, multi-tenancy en een standaard Web API. Je schrijft geen front-endcode.

Drie dingen maken het anders:

- **Eén velddefinitie, elke pagina volgt.** De backend publiceert veldmetadata op `/meta`; elke skin rendert daaruit lijsten, formulieren, zoeken en detailpagina's. Voeg je een kolom toe aan de entiteit, dan past de interface zich automatisch aan.
- **Eén backend, veel front-ends.** Generatie 3 is API-first met een gescheiden front-end. Dezelfde backend werkt met de officiële Vue-skin en 10 onafhankelijke skins (React, Angular, Svelte en meer). Eén pakketverwijzing wijzigt het uiterlijk.
- **Bewezen in productie.** Dezelfde code draait de publieke demo <https://cube.newlifex.com> en het NewLife-gebruikerscentrum <https://sso.newlifex.com>. De datalaag heeft één enkele tabel met 10 miljard rijen verwerkt.

**Inhoud**: [Wat het kan](#wat-het-kan) · [Screenshots](#screenshots) · [Aan de slag](#aan-de-slag) · [Twee generaties](#twee-generaties) · [Skin-matrix](#skin-matrix) · [Gebruikerscentrum](#newlife-gebruikerscentrum) · [Documentatie](#documentatie)

## Wat het kan

| Je hebt nodig | Cube levert |
| --- | --- |
| Een beheerbackend voor je tabellen | `EntityController<T>`: lijst, detail, toevoegen, wijzigen, verwijderen, bulkverwijderen, zoeken, exporteren, grafieken en wijzigingslogboek, vanuit één controllerklasse |
| Gebruikers, rollen en rechten | Ingebouwd model voor gebruikers, rollen, menu's en actierechten. De eerste gebruiker wordt beheerder |
| Een gebruikerscentrum of SSO | OAuth 2.0-server, SSO-client en -server, JWT, externe aanmeldingen, MFA en e-mail-/sms-verificatie |
| Multi-tenant SaaS | Eén schakelaar voor tenantisolatie, tenantmenu's, tenantvelden en wisselen van tenant tijdens runtime |
| API's voor andere clients | RESTful CRUD, `/meta`-veldmetadata, Swagger/Scalar-documentatie en een standaard `ApiResponse`-envelope |
| Veel data | XCode ORM met automatische sharding, lees-/schrijfsplitsing en second-level cache; bewezen met één tabel van 10 miljard rijen |
| AI | Ingebouwde assistent: chat, formulieren invullen, data-inzicht en SSE-streaming |
| Meertaligheid | Localisatie in de backend tijdens runtime (32 locales) plus een gedeeld front-endwoordenboek in 11 talen (`@newlifex/cube/i18n`); systeemnaam, menu's en `/meta`-velden volgen de taal van het verzoek |
| Elke front-end | Officiële Vue-skin plus 10 onafhankelijke skins, allemaal aangestuurd door dezelfde metadata |

## Screenshots

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="Werkbank"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="Aanmelden"></a><br><sub>Aanmelden · captcha / OAuth / tenant</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="Lijst"></a><br><sub>Lijst · zoeken / kolommen / grafiekweergave</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="Formulier"></a><br><sub>Formulier · metadatagestuurde invoervelden</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="Accountcentrum"></a><br><sub>Accountcentrum · profiel & beveiliging</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="AI-assistent"></a><br><sub>AI-assistent · streamingchat & formulierinvulling</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="Donker thema"></a><br><sub>Donker thema</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="Mobiel"></a><br><sub>Mobiele indeling</sub></td>
  </tr>
</table>

## Aan de slag

### Start eerst het kant-en-klare gebruikerscentrum

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

Open de URL die in de console wordt getoond en meld je aan met `admin/admin`. De eerste gebruiker wordt beheerder. Je krijgt een werkend gebruikerscentrum met gebruikers, rollen, menu's, rechten, OAuth/SSO en auditlogboeken. Het project voegt geen entiteiten, tabellen of democontrollers toe; een schone start toont alleen de ingebouwde menu's **Systeem** en **Cube-beheer**.

### Maak je eigen project

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### Een tabel toevoegen

```csharp
[Menu(100)]
public class StudentController : EntityController<Student>
{
    static StudentController()
    {
        ListFields.RemoveField("Secret");
    }
}
```

Dat is al het front-endwerk. Cube genereert de lijst, het formulier, de zoekfunctie, de detailpagina en de API uit de entiteitsmetadata.

## Twee generaties

| | Generatie 2 (MVC) | Generatie 3 (API, aanbevolen) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| Rendering | Server-side Razor | SPA met gescheiden front-end |
| Skins | ACE (standaard) en Layui; 7 bevroren thema's | Officiële Vue + 10 onafhankelijke skins |
| Geschikt voor | Bestaande MVC-projecten en serverside gerenderde pagina's | Nieuwe projecten, meerdere front-ends, mobiel en mini-programma's |
| Gebruikerscentrum | `CubeSSO` | `UserCenter` |

## Skin-matrix

### Generatie 2 (MVC): ACE en Layui zijn de gangbare keuzes

| Skin | Stack | Locatie | Status |
| --- | --- | --- | --- |
| **ACE** (standaard) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | Onderhouden |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | Onderhouden |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | Deze repository, aparte NuGet-pakketten | Bevroren: compileert alleen, geen nieuwe functies |

### Generatie 3 (API): officiële Vue + 10 onafhankelijke skins

| Skin | Stack | Repository |
| --- | --- | --- |
| **Vue** (officieel) | Vue 3 + Element Plus | `NewLife.Cube.Vue` in deze repository |
| React | React 19 + Ant Design 6 | [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) |
| ArcoVue | Vue 3 + Arco Design Vue | [NewLife.Cube.ArcoVue](https://github.com/NewLifeX/NewLife.Cube.ArcoVue) |
| Soybean | Vue 3 + Soybean Admin + Element Plus | [NewLife.Cube.Soybean](https://github.com/NewLifeX/NewLife.Cube.Soybean) |
| NaiveUI | Vue 3 + Naive UI | [NewLife.Cube.NaiveUI](https://github.com/NewLifeX/NewLife.Cube.NaiveUI) |
| Vuetify | Vue 3 + Vuetify 3 | [NewLife.Cube.Vuetify](https://github.com/NewLifeX/NewLife.Cube.Vuetify) |
| TDesign | Vue 3 + TDesign | [NewLife.Cube.TDesign](https://github.com/NewLifeX/NewLife.Cube.TDesign) |
| MUI | React 19 + MUI 6 | [NewLife.Cube.MUI](https://github.com/NewLifeX/NewLife.Cube.MUI) |
| Shadcn | React 19 + Radix UI + Tailwind CSS 4 | [NewLife.Cube.Shadcn](https://github.com/NewLifeX/NewLife.Cube.Shadcn) |
| Angular | Angular 19 + NG-ZORRO | [NewLife.Cube.Angular](https://github.com/NewLifeX/NewLife.Cube.Angular) |
| Svelte | SvelteKit 2 + Svelte 5 + Tailwind CSS 4 | [NewLife.Cube.Svelte](https://github.com/NewLifeX/NewLife.Cube.Svelte) |

> Alle skins van generatie 3 gebruiken dezelfde backendmetadata en het gedeelde npm-pakket `@newlifex/cube`. Verwijs je een skinpakket (of -project), dan ontdekt Cube het; kies de actieve skin met de instelling `SpaSkin`. `NewLife.Cube.Vue`, `NewLife.Cube.React`, `NewLife.Cube.ArcoVue` en `NewLife.Cube.Soybean` staan al op NuGet; de overige skins worden vanuit hun eigen repository gebouwd.

## NewLife-gebruikerscentrum

`UserCenter/` is een uitrolbaar gebruikerscentrum op basis van generatie 3. Het is bewust een dunne host: geen eigen entiteiten, tabellen, democontrollers of testmodellen — alleen opstarten, authenticatie en de ingebouwde menu's **Systeem** en **Cube-beheer**. Bedrijfsgegevens komen uit de bestaande Cube/SSO-tabellen, dus een schone start levert gebruikers, rollen, menu's, rechten, OAuth/SSO, multi-tenancy en beveiligingsaudit zonder datamigratie.

Elke skinrepository van generatie 3 bevat hetzelfde `UserCenter`-project, gekoppeld aan die skin. Wil je het uiterlijk van je gebruikerscentrum wijzigen, publiceer dan de `UserCenter` van die repository; de database, rechten en gegevens blijven gelijk. Zo kan één gebruikerscentrum 10 skins wisselen zonder datamigratie.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

Standaardaanmelding: `admin/admin`; de eerste gebruiker wordt beheerder.

## Online demo's

| Site | Wat het toont |
| --- | --- |
| <https://cube.newlifex.com> | Demo van generatie 3 met de officiële Vue-skin |
| <https://sso.newlifex.com> | NewLife-gebruikerscentrum (MVC-editie, wordt vervangen door `UserCenter`) |
| <https://cube3.newlifex.com> | API-documentatie met Swagger en Scalar |

## Platformondersteuning

| Onderdeel | Dekking |
| --- | --- |
| Doelframeworks | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| Besturingssysteem en CPU | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| Databases | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | 21 smokescenario's voor de niet-MVC-basis, uitgevoerd als JIT/AOT-paren |

## Documentatie

- Cube-handleiding: <https://newlifex.com/cube>
- XCode-handleiding: <https://newlifex.com/xcode>
- Handleiding van de kernbibliotheek: <https://newlifex.com/core>
- Vereisten, functielijst en architectuur (Chinees): [`Doc/`](Doc/)

## Bijdragen

- Front-endwerk: lees eerst [`Doc/规范/前端.md`](Doc/规范/前端.md).
- Bouwen en testen: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` en `dotnet test XUnitTest -c Release`.
- Nieuwe issues: beschrijf het scenario, de verwachting en de reproductie; vermeld bij prestatiethema's het datavolume.
- Nieuwe skins: houd ze in een aparte repository met een README die de build uitlegt.
- Controleer of alle doelframeworks compileren voordat je een bijdrage instuurt.

## Ecosysteemkaart

NewLife is een gelaagd ecosysteem van onafhankelijk geversioneerde open-sourceprojecten. De onderstaande kaart wordt woordelijk gedeeld door elke NewLife-repository; elk project linkt naar zijn repository en zijn primaire NuGet-pakket.

| Project | Wat het doet | Downloads |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Logboekregistratie, configuratie, caching, netwerken, serialisatie, planning en APM-tracing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Data-middleware: enkele tabellen op de schaal van tientallen miljarden rijen, automatische sharding, lees-/schrijfsplitsing, meer dan 10 databases. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hoogperformante netwerkbibliotheek: 1,77 miljoen pps / 14,5 Gbps op één machine (TCP 1KB, 2026-10), 4 miljoen langdurige TCP-verbindingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Protocolcommunicatie en RPC-framework voor client/server-toepassingen en IoT-apparaten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Installeert .NET-toepassingen als OS-daemons: Windows-services en Linux-systemd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | `dotnet new`-projectsjablonen voor console-, web-, API-, service-, data- en IoT-projecten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Data en messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Redis-client met latentie in microseconden, miljoenen bewerkingen per seconde en ingebouwde berichtenwachtrijen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Volledig beheerde RocketMQ-client voor Apache RocketMQ en Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-client en -server, inclusief connectiviteit met Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybride database in C#: ingebed of via het netwerk, relationeel, tijdreeksen, berichtenwachtrij en KV in één. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | MySql-stuurprogramma en hulplaag bovenop de NewLife-gegevensstack. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Volledig beheerd TDengine ADO.NET-stuurprogramma met REST-, WebSocket- en native RPC-transport, zonder native afhankelijkheden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Zuiver C# ADO.NET-stuurprogramma voor Presto/Trino zonder afhankelijkheden van derden, met XCode-ORM-integratie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web en gedistribueerd** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Snel framework voor beheerplatforms: machtigingen, SSO, OAuth-server en CRUD-scaffolding. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Ontkoppeld front-endvoorbeeld voor Cube: WebAPI-backend met Swagger plus React-, Vue- en Blazor-clients. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Gedistribueerd serviceplatform: knooppuntbeheer, APM, configuratiecentrum, registry en releasecentrum. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform voor gedistribueerde taken en realtime gegevensplanning met sharding, herhalingen en backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI en vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Uniforme client voor 46 LLM-aanbieders plus ChatAI, een direct bruikbare webchattoepassing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Volledig beheerde imaging-basis: pixelmodel, codec-contracten, tekenen en metadata zonder native afhankelijkheden. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Vision-algoritmen: OCR, barcodes, objectdetectie en gezichtsherkenning bovenop NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Tabelgebaseerd machine learning voor .NET: zet databasetabellen en Excel-bladen om in inzetbare voorspellings- en classificatiemodellen. | — |
| **Industrie en IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-standaardbibliotheek met protocolcontracten en apparaatabstracties. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Modbus TCP/RTU/ASCII-implementatie bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi Melsec-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Communicatiestuurprogramma voor Schneider-PLC's, gebouwd op Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC-client voor industriële gegevenstoegang. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet-protocolstack voor gebouwautomatisering. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN-protocol met laag energieverbruik voor IoT-verbindingen over lange afstand. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lichtgewicht open-source-IoT-platform met gateway- en apparaatbeheer. | — |
| **Voertuigtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808-protocol voor voertuigpositionering: meer dan 70 berichtlichamen, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809-platform-naar-platformprotocol voor vervoersautoriteiten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078-voertuigvideo: RTP-parsing, FLV/fMP4-remuxing en live streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domeincomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Eén pakket voor Excel, Word, PPT, PDF en meer dan 15 documentindelingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformonafhankelijke audio: codecs, apparaat-I/O, DSP, containers en streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Videocodecs, containerindelingen, frameverwerking en streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Uniforme interface voor Baidu, AMap, Tencent en Tianditu met geocodering en coördinatenconversie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-geolocatie met een offline memory-mapped database en een online-API als terugvaloptie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Bibliotheek voor het herkennen van Chinese feestdagen en compensatiewerkdagen, met ingebouwde jaarlijkse gegevens en ondersteuning voor maanfeesten, volledig offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Hulpmiddelen en producten** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Ontwikkelaarstoolbox: netwerk, seriële poort, crypto, regex, Modbus en MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Uitbreidingen voor unit-tests: testbasisklassen, datagestuurde tests en hulpmiddelen voor dependency injection. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Zelf gehost Git-systeem voor broncodebeheer. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installeert automatisch de juiste .NET-runtime wanneer het vanuit een oudere host wordt gestart. | — |

> Badges tonen het primaire pakket van elk project; thema-, extensie- en satellietpakketten staan op de bijbehorende NuGet-pagina's. De meer dan 30 pakketten die hier niet zijn vermeld (FTP, Office-extensies, protocolstuurprogramma's en meer) zijn beschikbaar binnen de [NewLifeX-organisatie](https://github.com/NewLifeX) en op [newlifex.com](https://newlifex.com).

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Het NewLife-team is opgericht in 2002 en werkt al meer dan twee decennia aan het .NET- en IoT-ecosysteem. Het onderhoudt bijna 100 open-sourceprojecten (waarvan 44 kernprojecten in deze kaart) en levert geïntegreerde software- en hardwareoplossingen voor de energie-, logistiek-, gezondheidszorg-, industriële automatiserings- en internetsector. Ons motto is “leren kent geen anciënniteit — beheersing verdient respect”.

De open-sourcecomponenten zijn <!--nuget-total:start-->6.48M<!--nuget-total:end--> keer gedownload van NuGet (ecosysteembreed, stand 2026-10).

Website: https://newlifex.com · Open-sourceorganisatie: https://github.com/NewLifeX

<details>
<summary>WeChat-officieel account: 智能大石头 (scan om te volgen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licentie

Dit project valt onder de [MIT-licentie](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); het strong-name-certificaat `newlife.snk` is gepubliceerd zodat je zelf assembly's kunt bouwen en vervangen, en de broncode mag zonder naamsvermelding worden gewijzigd en herverdeeld.

> Als dit project nuttig voor je is, geef het dan een ster, deel het met je team of dien verbeteringen in via Issue/PR.
