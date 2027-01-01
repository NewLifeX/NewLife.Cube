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

Het NewLife-ecosysteem is opgebouwd uit afhankelijkheidslagen; projecten hebben elk hun eigen versie en releasecyclus. De onderstaande kaart is in alle NewLife-repositories woord voor woord gelijk; elk project linkt naar de broncode-repository en het bijbehorende NuGet-pakket.

| Project | Wat het doet | Downloads |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | De kernbibliotheek waarop het NewLife-ecosysteem voortbouwt: één pakket voor logboekregistratie, configuratie, caching, netwerken, serialisatie, planning en APM-tracing, met hoge prestaties en beperkte geheugentoewijzingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Hoogperformante .NET-data-middleware die met meerlaagse caching, automatische sharding over tabellen en databases en sterk getypeerde query's tabellen met tientallen miljarden rijen aankan en met tientallen databases werkt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hoogperformante .NET-netwerkbibliotheek met ondersteuning voor TCP/UDP en SRMP; op één machine gemeten: 1,77 miljoen pps en 4 miljoen langdurige verbindingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Uniform .NET-framework voor communicatie op afstand dat RPC, streaming-pushes, apparaatopdrachten en automatische updates over SRMP, HTTP en WebSocket uitvoert. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Platformonafhankelijk serviceframework voor langdurig draaiende .NET-toepassingen: installeert een programma als systeemservice en voorziet in uniform starten en stoppen, monitoring, herstarten en zelfherstel. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Verzameling `dotnet new`-projectsjablonen voor NewLife: voor onder meer beheeromgevingen, WebApi, datalagen, achtergrondtaken, systeemdaemons en netwerkservices. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Opslag en messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Hoogperformante Redis-client voor .NET: latentie in microseconden, een ingebouwde verbindingspool en berichtenwachtrij, en ondersteuning voor Alibaba Cloud, Tencent Cloud en Huawei Cloud Redis. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Volledig beheerde .NET-client voor RocketMQ: ondersteunt zowel Remoting als gRPC, heeft geen afhankelijkheden van derden en werkt met Apache RocketMQ en meerdere cloud-berichtenwachtrijen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-implementatie zonder afhankelijkheden van derden: één pakket levert zowel client als broker, dekt versies 3.1 tot en met 5.0 en bevat clustering, bridging en een regelengine. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Pure C#-hybride database: draait zowel ingebed als via het netwerk; één engine combineert relationele opslag, tijdreeksen, een berichtenwachtrij en sleutel-waardopslag, en voor back-up en migratie volstaat het kopiëren van een map. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pure C#-ADO.NET-stuurprogramma voor MySQL zonder afhankelijkheden van derden: verhoogt de doorvoer via pipelining van batchschrijfacties en end-to-end asynchrone verwerking; ondersteunt XCode en EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pure C#-ADO.NET-stuurprogramma voor TDengine: kiest op basis van het adres automatisch REST, WebSocket of native RPC; de eerste twee vragen geen lokale dynamische bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pure C#-ADO.NET-stuurprogramma zonder afhankelijkheden van derden: één pakket werkt met PrestoDB en Trino, is primair afgestemd op XCode en ondersteunt alleen-lezen-gebruik met EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web en gedistribueerd** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Snelle ontwikkelingsbasis voor .NET-beheeromgevingen: definieer een entiteit en krijg direct een beheeromgeving met gebruikersmachtigingen en standaard-API's; SSO, een OAuth-server en multitenancy zijn ingebouwd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Frontend voor NewLife.Cube op basis van Vue 3 en Element Plus: zodra de backend controllers en veldmetadata definieert, zijn werkende CRUD-pagina's beschikbaar; ondersteunt gedeeltelijke overschrijving en opbouw als microfrontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Frontend voor NewLife.Cube op basis van React 19 en Ant Design 6: genereert lijsten en formulieren uit de veldmetadata van de backend; met NewLife.Cube en één pakketverwijzing krijg je een complete beheeromgeving. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Brengt serviceregistratie en -detectie, configuratie, monitoring, releases en gateways voor gedistribueerde toepassingen samen in één platform; aansluiten kost twee regels code in de toepassing en één agent per knooppunt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Gedistribueerd .NET-platform voor taakplanning en realtime gegevensverwerking: splitst grote taken in parallelle shards en probeert mislukte uitvoeringen automatisch opnieuw; de zakelijke logica bestaat uit één Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, gebruikersinterface en vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Open-source AI-basisbibliotheek voor .NET: ontsluit 47 modelaanbieders via één uniforme IChatClient-interface en biedt functieaanroepen, MCP, multimodale verwerking en multi-agentmogelijkheden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Open-source standaard-webchatsysteem en AI-gateway op basis van NewLife.AI: biedt gesprekken met meerdere modellen en beheer van skills en verbruik, en kan zelfstandig worden uitgerold of in ASP.NET Core worden ingebed. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Volledig beheerde beeldbibliotheek voor .NET: codeert en decodeert meerdere formaten, verwerkt pixels en rendert 2D zonder systeemgrafische componenten, en ondersteunt NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Platformonafhankelijk UI-framework voor industriële HMI, monitoringspanelen en kantoortoepassingen op een onafhankelijke Chinese IT-stack: volledig beheerd, met een UI-boom, lay-out, stijlen en invoerrouting; native bridges krijgen voorrang en eigen rendering dient als terugval. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Bibliotheek voor visuele analyse op .NET: zet pixels om in doorzoekbare resultaten voor tekst, barcodes, objecten en gezichten waarop beslissingen kunnen worden gebaseerd; de herkenningsengine is verwisselbaar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine-learning-bibliotheek voor .NET met tabelgegevens en datastromen: maakt in vier stappen—gegevens ophalen, trainen, opslaan en voorspellen—van bedrijfstabellen inzetbare modellen en hergebruikt externe trainingsresultaten via ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrie en IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-standaardbibliotheek: definieert uniforme stuurprogramma-interfaces, een apparaatmodel en transportcontracten, scheidt IoT-platforms van hardwaredrivers en levert algemene drivers voor onder meer seriële poorten, TCP en HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Industriële Modbus-protocolbibliotheek met zowel master als slave, 19 functiecodes en TCP/UDP/RTU/ASCII-transport; ondersteunt het samenvoegen van aaneengesloten adressen voor batchgewijze uitlezing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens S7-protocolbibliotheek: biedt volledig beheerde toegang tot onder meer de series S7-200 tot en met S7-1500, ondersteunt het lezen en schrijven van DB's en I/O-gebieden, bevat een PLC-simulator en kan als IoT-standaarddriver dienen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-PLC-protocolbibliotheek: dekt netwerk- en seriële modellen via FINS/TCP, FINS/UDP en HostLink en biedt lezen en schrijven van geheugengebieden en apparaatbewaking zonder afhankelijkheden van derden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi Melsec-PLC-communicatiebibliotheek: dekt onder meer de FX-, Q- en iQ-R-series via seriële FxLinks en MC- en SLMP-ethernetframes; volledig beheerd en zonder afhankelijkheid van commercieel gelicentieerde bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Communicatiestuurprogramma voor Schneider-PLC's: interpreteert native adressen zoals %MW, %M, %I en %QW via Modbus TCP en verbergt protocoldetails achter taggebaseerd lezen en schrijven met automatische typeconversie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Protocolstuurprogramma's voor OPC UA en OPC DA: verenigen beide soorten OPC-servers achter één IoT-interface voor puntuitlezing en -schrijving en retourneren resultaten met kwaliteitscode en tijdstempel; bedoeld voor procesbesturing en gegevensverzameling in de productie. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Volledig beheerde BACnet/IP-protocolstack voor gebouwautomatisering: apparaatdetectie, lezen en schrijven van eigenschappen, COV-abonnementen op wijzigingen en alarmafhandeling; zowel client als server, inzetbaar als IoT-platformdriver. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Volledige LoRaWAN-stack voor netwerk- en applicatieservers in pure C#: koppelt Semtech-gateways en verzorgt OTAA/ABP-toetreding, Class A/C-downlinkplanning en gegevensopslag. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lichtgewicht IoT-platform en edge-gateway: verzamelt zuidwaarts apparaatgegevens met NewLife.IoT-drivers en rapporteert en stuurt besturingen noordwaarts via HTTP/MQTT; bruikbaar als vertrekpunt voor een eigen platform. | — |
| **Voertuigtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | End-to-end keten voor voertuigpositionering en -monitoring met JT/T 808: dekt de edities 2011, 2013 en 2019 en meer dan 70 berichtlichamen, plus TCP-gateway, webbeheer en services die de gegevens verwerken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809-protocol voor de koppeling van platforms: biedt client en server voor transporttoezichthoudende platforms op hoger en lager niveau, ondersteunt versleutelde verbindingen en dekt zakelijke berichten uit 2011, 2013 en 2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078-protocol voor voertuigvideo: parseert RTP en remuxt naar FLV/fMP4; biedt TCP/UDP-toegang, livestreaming via HTTP/WebSocket en weergave van opnamen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domeincomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Open-source bibliotheek voor kantoordocumenten op .NET: leest en schrijft Excel, Word, PPT, PDF en andere formaten via één interface zonder externe afhankelijkheden, en biedt voor AI-bewerking structuursnapshots en ankerpatches. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformonafhankelijke audiobibliotheek voor .NET: primair volledig beheerd, met codecs, DSP, spraakvoorbewerking en het lezen en schrijven van containers; signaalketens zijn vrij samen te stellen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Videobibliotheek voor .NET voor IoT-bewaking en realtime streaming: organiseert codecs, containers en het pushen van streams via een framegebaseerde API en dekt videoscenario's zoals ONVIF en GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Verenigt Baidu, AMap, Tencent, Tianditu en andere geoservices achter één IMap-interface, met ingebouwde coördinatenconversie en circuitbreakers voor meerdere sleutels; het wisselen van provider vereist geen codewijziging. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-geolocatiebibliotheek voor servers: zoekt offline via een memory-mapped binaire zoekopdracht zonder de volledige tabel te laden, biedt optioneel online opzoeking met cache en werkt gegevensbestanden automatisch bij. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Offline bibliotheek met Chinese feestdagen voor aanwezigheidsregistratie, roostering en facturatie: bevat de feestdagen en compensatiewerkdagen van eerdere jaren, kan toekomstige jaren berekenen en omvat ook de maankalender en de 24 zonneperioden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Hulpmiddelen en producten** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Platformonafhankelijke offline gereedschapskist voor ontwikkelaars en beheerders: bundelt dagelijkse functies zoals codegeneratie, foutopsporing van netwerken en industriële apparaten, versleuteling en ontsleuteling, reguliere expressies en tekstverwerking. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Bibliotheek voor het bepalen van de uitvoeringsvolgorde van xUnit-tests: voert tests uit in broncodevolgorde of gebruikt het `TestOrder`-attribuut voor prioriteit, zodat tests met onderlinge afhankelijkheden in de verwachte volgorde draaien. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host voor proxyservers: één proces beheert tegelijk NAT-portforwarding en HTTP-forward- en reverseproxy's, kan als systeemservice worden geïnstalleerd en ondersteunt hot reload van configuratie en NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Direct inzetbaar Git-platform voor zelfhosting: ondersteunt openbare en privé-repositories en rechten op team- en persoonlijk niveau, met ingebouwde codebrowser, Blame-beoordeling en audittrail. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installatieprogramma voor de .NET-runtime dat vanuit een oudere host kan starten: kiest automatisch de juiste LTS- of STS-versie voor het systeem en installeert deze stil, ook op oudere Windows- en Linux-systemen. | — |

> De badges tonen het primaire NuGet-pakket van elk project; bij OPC worden de UA- en DA-pakketten naast elkaar weergegeven. Andere thema-, extensie- en satellietpakketten staan op de betreffende NuGet-pagina's. Overige componenten die niet in de tabel staan (Office-extensies, protocolstuurprogramma's, skins enzovoort) vind je bij de [NewLifeX-organisatie](https://github.com/NewLifeX) en op [newlifex.com](https://newlifex.com).

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Het NewLife-team werd in 2002 opgericht en werkt al meer dan twintig jaar aan het .NET-, IoT- en AI-ecosysteem. Het leidt bijna honderd open-sourceprojecten (waarvan 48 kernprojecten in de ecosysteemkaart staan) en heeft als motto: “leren kent geen anciënniteit — beheersing verdient respect”.

De open-sourceprojecten bestrijken onder meer energie, logistiek en pakketbezorging, gezondheidszorg, voertuigelektronica, industriële besturing, onderwijs, grensoverschrijdende e-commerce, bedrijfsbeheer, internet, big data en Chinese IT-innovatie, en bieden deze sectoren geïntegreerde software- en hardwareoplossingen.

De open-sourcecomponenten zijn <!--nuget-total:start-->6.97M<!--nuget-total:end--> keer gedownload van NuGet (ecosysteembreed, stand 2026-12).

Website: https://newlifex.com · Open-sourceorganisatie: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat-officieel account: 智能大石头 (scan om te volgen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licentie

Dit project valt onder de [MIT-licentie](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); het strong-name-certificaat `newlife.snk` is gepubliceerd zodat je zelf assembly's kunt bouwen en vervangen, en de broncode mag zonder naamsvermelding worden gewijzigd en herverdeeld.

> Als dit project nuttig voor je is, geef het dan een ster, deel het met je team of dien verbeteringen in via Issue/PR.
