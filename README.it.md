# NewLife.Cube (魔方) - trasforma una tabella di database in un sistema di amministrazione funzionante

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ Questa traduzione può essere meno aggiornata; il [README in inglese](README.md) è la versione di riferimento.

**NewLife.Cube è un framework web .NET che trasforma una tabella di database in un sistema di amministrazione funzionante.** Fornisci una classe entità (o indica una tabella); ottieni login, utenti, ruoli, menu, permessi per singola azione, pagine di elenco/dettaglio/aggiunta/modifica/eliminazione, ricerca, esportazione, grafici, log di audit, multi-tenant e una Web API standard. Non scrivi codice front-end.

Tre cose lo distinguono:

- **Un campo definito una volta, tutte le pagine lo seguono.** Il back-end pubblica i metadati dei campi su `/meta`; ogni skin genera da lì elenchi, form, ricerca e pagine di dettaglio. Aggiungi una colonna all'entità e l'interfaccia si aggiorna da sola.
- **Un back-end, molti front-end.** La generazione 3 è API-first e separa il front-end. Lo stesso back-end funziona con lo skin ufficiale Vue e 10 skin indipendenti (React, Angular, Svelte e altri). Cambiare un riferimento di pacchetto cambia l'aspetto.
- **Collaudato in produzione.** Lo stesso codice alimenta la demo pubblica <https://cube.newlifex.com> e il centro utenti NewLife <https://sso.newlifex.com>. Il livello dati ha gestito una singola tabella da 10 miliardi di righe.

**Indice**: [Cosa può fare](#cosa-può-fare) · [Screenshot](#screenshot) · [Come si usa](#come-si-usa) · [Due generazioni](#due-generazioni) · [Matrice degli skin](#matrice-degli-skin) · [Centro utenti](#centro-utenti-newlife) · [Documentazione](#documentazione)

## Cosa può fare

| Ti serve | Cube ti offre |
| --- | --- |
| Un back-end di amministrazione per le tue tabelle | `EntityController<T>`: elenco, dettaglio, aggiunta, modifica, eliminazione, eliminazione multipla, ricerca, esportazione, grafici e log delle modifiche con un'unica classe controller |
| Utenti, ruoli e permessi | Modello integrato di permessi per utente/ruolo/menu/azione. Il primo utente diventa amministratore |
| Un centro utenti o SSO | Server OAuth 2.0, client/server SSO, JWT, login esterni, MFA e verifica via e-mail/SMS |
| SaaS multi-tenant | Un interruttore per l'isolamento dei tenant, con menu e campi dedicati e cambio tenant a runtime |
| API per altri client | CRUD RESTful, metadati dei campi `/meta`, documentazione Swagger/Scalar e l'envelope standard `ApiResponse` |
| Grandi volumi di dati | ORM XCode con sharding automatico, separazione lettura/scrittura e cache di secondo livello; collaudato con una singola tabella da 10 miliardi di righe |
| IA | Assistente integrato: chat, compilazione dei form, analisi dei dati e streaming SSE |
| Multilingua | Localizzazione a runtime del back-end (32 lingue) più un dizionario front-end condiviso in 11 lingue (`@newlifex/cube/i18n`); nome del sistema, menu e campi `/meta` seguono la lingua della richiesta |
| Qualsiasi front-end | Skin Vue ufficiale più 10 skin indipendenti, tutti guidati dagli stessi metadati |

## Screenshot

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="Workbench"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="Accesso"></a><br><sub>Accesso · captcha / OAuth / tenant</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="Elenco"></a><br><sub>Elenco · ricerca / colonne / vista grafico</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="Form"></a><br><sub>Form · controlli guidati dai metadati</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="Centro account"></a><br><sub>Centro account · profilo e sicurezza</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="Assistente IA"></a><br><sub>Assistente IA · chat in streaming e compilazione dei form</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="Tema scuro"></a><br><sub>Tema scuro</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="Mobile"></a><br><sub>Layout mobile</sub></td>
  </tr>
</table>

## Come si usa

### Avvia prima il centro utenti pronto all'uso

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

Apri l'URL stampato nella console e accedi con `admin/admin`. Il primo utente diventa amministratore. Ottieni un centro utenti funzionante con utenti, ruoli, menu, permessi, OAuth/SSO e log di audit. Il progetto non aggiunge entità, tabelle o controller demo; a ogni nuova esecuzione vedi solo i menu integrati **System** e **Cube management**.

### Crea il tuo progetto

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### Aggiungi una tabella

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

Questo è tutto il lavoro sul front-end. Cube genera elenco, form, ricerca, dettaglio e API dai metadati dell'entità.

## Due generazioni

| | Generazione 2 (MVC) | Generazione 3 (API, consigliata) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| Rendering | Razor lato server | SPA con front-end separato |
| Skin | ACE (predefinito) e Layui; 7 temi congelati | Vue ufficiale + 10 skin indipendenti |
| Ideale per | Progetti MVC esistenti e pagine renderizzate lato server | Nuovi progetti, più front-end, mobile e mini-programmi |
| Centro utenti | `CubeSSO` | `UserCenter` |

## Matrice degli skin

### Generazione 2 (MVC): ACE e Layui sono le scelte più comuni

| Skin | Stack | Posizione | Stato |
| --- | --- | --- | --- |
| **ACE** (predefinito) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | Mantenuto |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | Mantenuto |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | Questo repository, pacchetti NuGet separati | Congelati: solo compilazione, nessuna nuova funzionalità |

### Generazione 3 (API): Vue ufficiale + 10 skin indipendenti

| Skin | Stack | Repository |
| --- | --- | --- |
| **Vue** (ufficiale) | Vue 3 + Element Plus | `NewLife.Cube.Vue` in questo repository |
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

> Tutti gli skin della generazione 3 usano gli stessi metadati del back-end e il pacchetto npm condiviso `@newlifex/cube`. Fai riferimento a un pacchetto skin (o progetto) e Cube lo rileva; scegli lo skin attivo con l'impostazione `SpaSkin`. `NewLife.Cube.Vue`, `NewLife.Cube.React`, `NewLife.Cube.ArcoVue` e `NewLife.Cube.Soybean` sono già su NuGet; gli altri skin si compilano nei rispettivi repository.

## Centro utenti NewLife

`UserCenter/` è un centro utenti distribuibile basato sulla generazione 3. È volutamente un host sottile: nessuna entità, tabella, controller demo o modello di test personalizzato — solo avvio, autenticazione e i menu integrati **System** e **Cube management**. I dati di business provengono dalle tabelle Cube/SSO esistenti, quindi una nuova esecuzione ti dà utenti, ruoli, menu, permessi, OAuth/SSO, multi-tenant e audit di sicurezza senza migrazione dei dati.

Ogni repository di skin della generazione 3 distribuisce lo stesso progetto `UserCenter` collegato a quello skin. Per cambiare l'aspetto del tuo centro utenti, pubblica lo `UserCenter` di quel repository; database, permessi e dati restano gli stessi. È così che un unico centro utenti può ruotare 10 skin senza migrazione dei dati.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

Login predefinito: `admin/admin`; il primo utente diventa amministratore.

## Demo online

| Sito | Cosa mostra |
| --- | --- |
| <https://cube.newlifex.com> | Demo della generazione 3 con lo skin Vue ufficiale |
| <https://sso.newlifex.com> | Centro utenti NewLife (edizione MVC, in fase di sostituzione con `UserCenter`) |
| <https://cube3.newlifex.com> | Documentazione API con Swagger e Scalar |

## Piattaforme supportate

| Voce | Copertura |
| --- | --- |
| Framework di destinazione | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| Sistema operativo e CPU | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| Database | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | 21 scenari smoke per la base non-MVC, eseguiti in coppie JIT/AOT |

## Documentazione

- Tutorial di Cube: <https://newlifex.com/cube>
- Tutorial di XCode: <https://newlifex.com/xcode>
- Tutorial della libreria principale: <https://newlifex.com/core>
- Requisiti, elenco delle funzionalità e architettura (in cinese): [`Doc/`](Doc/)

## Contribuire

- Lavoro sul front-end: leggi prima [`Doc/规范/前端.md`](Doc/规范/前端.md).
- Compilazione e test: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` e `dotnet test XUnitTest -c Release`.
- Nuove issue: descrivi scenario, aspettative e riproduzione; per i temi di prestazioni indica la scala dei dati.
- Nuovi skin: tienili in un repository separato con un README che spiega la compilazione.
- Assicurati che tutti i framework di destinazione compilino prima di inviare.

## Mappa dell'ecosistema

NewLife è un ecosistema organizzato per livelli di dipendenza: ogni progetto ha una versione e un rilascio indipendenti. La mappa seguente è riportata in modo identico in tutti i repository NewLife; ogni progetto rimanda al proprio repository e al pacchetto NuGet corrispondente.

| Progetto | Cosa fa | Download |
| --- | --- | --- |
| **Fondamenta** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Libreria principale dell'ecosistema NewLife: offre in modo unificato logging, configurazione, caching, rete, serializzazione, pianificazione temporizzata e tracciamento APM, coniugando alte prestazioni e allocazioni ridotte. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dati .NET ad alte prestazioni: grazie a cache a più livelli, sharding automatico di tabelle e database e query fortemente tipizzate, supporta tabelle singole da decine di miliardi di righe ed è compatibile con decine di database. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Libreria .NET ad alte prestazioni per la comunicazione di rete: supporta TCP/UDP e il protocollo SRMP; misurata su una singola macchina a 1,77 milioni di pps con 4 milioni di connessioni TCP persistenti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Framework unificato .NET per la comunicazione remota: trasporta RPC, push in streaming, invio di comandi ai dispositivi e aggiornamenti automatici su SRMP, HTTP e WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Framework di servizi multipiattaforma per applicazioni .NET a esecuzione prolungata: installa il programma come servizio di sistema e offre in modo uniforme avvio, arresto, monitoraggio, riavvio e autoripristino. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Insieme di modelli dotnet new per progetti NewLife: copre pannelli di amministrazione, WebApi, livello dati, attività in background, daemon di sistema e servizi di rete. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Archiviazione dati e messaggistica** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis .NET ad alte prestazioni: latenza nell'ordine dei microsecondi, pool di connessioni e code di messaggi integrati, con adattamento a Redis di Alibaba Cloud, Tencent Cloud e Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ .NET interamente gestito: supporta l'accesso con i protocolli Remoting e gRPC, ha zero dipendenze di terze parti ed è compatibile con Apache RocketMQ e diversi servizi di messaggistica cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Implementazione del protocollo MQTT senza dipendenze di terze parti: lo stesso pacchetto fornisce client e broker, copre le versioni dalla 3.1 alla 5.0 e include clustering, bridging e motore di regole. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Database ibrido in puro C#: funziona sia in modalità embedded sia in rete e unisce in un unico motore dati relazionali, serie temporali, code di messaggi e archiviazione chiave-valore; per il backup e la migrazione basta copiare la cartella. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Driver ADO.NET MySQL in puro C#, senza dipendenze di terze parti: aumenta il throughput con scritture batch pipeline e asincronia end-to-end, e supporta XCode ed EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Driver ADO.NET TDengine in puro C#: sceglie automaticamente REST, WebSocket o RPC nativo in base all'indirizzo e i primi due non richiedono librerie dinamiche locali. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Driver ADO.NET in puro C#, senza dipendenze di terze parti: un unico pacchetto è compatibile con PrestoDB e Trino, privilegia l'integrazione con XCode e supporta EF Core/EF6 in sola lettura. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web e sistemi distribuiti** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Infrastruttura per lo sviluppo rapido di pannelli di amministrazione .NET: basta definire un'entità per ottenere un back-office con autorizzazioni utente e API standard, con SSO, server OAuth e supporto multi-tenant integrati. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Skin frontend Vue 3 + Element Plus per Cube: dopo aver definito controller e metadati dei campi nel backend si ottengono pagine CRUD subito utilizzabili, con supporto a override parziali e composizione micro-frontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Skin frontend React 19 + Ant Design 6 per Cube: genera elenchi e form dai metadati dei campi del backend e, insieme a NewLife.Cube, basta aggiungere il pacchetto per ottenere un pannello di amministrazione completo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Piattaforma unica che raccoglie registrazione e discovery dei servizi, configurazione, monitoraggio, rilascio e gateway per applicazioni distribuite: per collegarsi bastano due righe di codice nell'applicazione e un agente installato su ogni nodo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Piattaforma di pianificazione distribuita di attività e calcolo dati in tempo reale in puro .NET: divide le attività grandi in shard paralleli e ritenta automaticamente in caso di errore; al business basta scrivere un Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **IA, interfacce e visione** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Libreria AI open source per .NET: connette 47 fornitori di servizi di modelli tramite l'interfaccia unificata IChatClient e offre chiamate a funzioni, MCP, multimodalità e capacità multi-agente. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Sistema di chat web standard open source e gateway AI basato su NewLife.AI: offre conversazioni con più modelli, gestione delle competenze e dell'utilizzo, e può essere distribuito in autonomia o incorporato in ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Libreria di imaging .NET interamente gestita: esegue decodifica e codifica in più formati, elaborazione dei pixel e rendering 2D senza componenti grafiche di sistema e supporta NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Framework di interfaccia multipiattaforma per HMI industriali, pannelli di monitoraggio e ambienti di ufficio basati su tecnologie informatiche domestiche cinesi: fornisce in modalità interamente gestita albero dell'interfaccia, layout, stili e routing degli input, con bridge nativi privilegiati e disegno personalizzato come fallback. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Libreria di comprensione visiva per .NET: trasforma i pixel in testo, codici a barre, oggetti e volti, risultati ricercabili e utili alle decisioni, con motori di riconoscimento sostituibili. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Libreria di machine learning per dati tabellari e di flusso per .NET: con quattro passaggi (acquisizione, addestramento, salvataggio e previsione) trasforma le tabelle aziendali in modelli distribuibili e riutilizza tramite ONNX i risultati di addestramenti esterni. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industriale e IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Libreria standard per l'IoT: definisce interfacce dei driver, modelli dei dispositivi e contratti di trasporto uniformi, separa la piattaforma IoT dai driver hardware e fornisce driver comuni per seriale, TCP, HTTP e altro. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Libreria del protocollo Modbus per l'industria: offre sia master sia slave, copre 19 codici funzione e i trasporti TCP/UDP/RTU/ASCII e supporta l'acquisizione in batch con fusione degli indirizzi contigui. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Libreria per il protocollo Siemens S7: accede in modalità interamente gestita alle serie da S7-200 a S7-1500, legge e scrive aree DB e ingressi/uscite, include un simulatore PLC e può essere usata come driver standard per IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Libreria per i protocolli PLC Omron: copre i modelli Ethernet e seriali con FINS/TCP, FINS/UDP e HostLink e, senza dipendenze di terze parti, legge e scrive aree di memoria e monitora i dispositivi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Libreria di comunicazione per PLC Mitsubishi: copre le serie FX, Q, iQ-R e altre con FxLinks seriale e frame Ethernet MC e SLMP; è interamente gestita e non dipende da librerie con licenza commerciale. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Driver di comunicazione per PLC Schneider: basato su Modbus TCP, interpreta indirizzi nativi come %MW, %M, %I e %QW e nasconde i dettagli del protocollo dietro letture e scritture per tag e conversioni automatiche di tipo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Driver per i protocolli OPC UA e OPC DA: unifica i due tipi di server OPC in un'interfaccia IoT di lettura e scrittura per punti, restituisce risultati con codice di qualità e timestamp ed è pensato per il controllo di processo e l'acquisizione in ambito manifatturiero. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stack del protocollo BACnet/IP per l'automazione degli edifici: implementa in modalità interamente gestita individuazione dei dispositivi, lettura e scrittura di proprietà, sottoscrizioni COV e gestione degli allarmi; dispone di client e server e può funzionare come driver per piattaforme IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Stack completo di network server e application server LoRaWAN: in puro C# si collega ai gateway Semtech e gestisce l'ingresso in rete OTAA/ABP, la pianificazione downlink Class A/C e la persistenza dei dati. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Piattaforma IoT leggera e gateway di edge: sul lato sud raccoglie i dati dai dispositivi tramite i driver NewLife.IoT, mentre sul lato nord li inoltra via HTTP/MQTT e distribuisce i comandi; può servire da base per piattaforme personalizzate. | — |
| **Telematica veicolare** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Catena completa per la localizzazione e il monitoraggio dei veicoli con JT/T 808: copre le tre edizioni 2011/2013/2019 del protocollo e oltre 70 corpi di messaggio, con gateway TCP, gestione Web e servizi di consumo dei dati. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protocollo di interconnessione tra piattaforme JT/T 809: fornisce client e server per le piattaforme di vigilanza dei trasporti di livello superiore e subordinato, supporta la cifratura del collegamento e copre i messaggi delle tre edizioni 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protocollo per il video a bordo veicolo JT/T 1078: analizza RTP e lo rimultiplexa in FLV/fMP4, offre accesso TCP/UDP, streaming live e riproduzione delle registrazioni via HTTP/WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Componenti di dominio** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Libreria open source per documenti d'ufficio .NET: legge e scrive in modo unificato Excel, Word, PPT, PDF e altri formati senza alcuna dipendenza esterna e, per l'editing assistito dall'IA, offre snapshot strutturali e patch basate su punti di ancoraggio. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Libreria di elaborazione audio multipiattaforma per .NET: privilegia implementazioni interamente gestite per codec, DSP, pre-elaborazione vocale e lettura/scrittura di contenitori, con catene di segnale liberamente componibili. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Libreria video .NET per il monitoraggio IoT e lo streaming in tempo reale: organizza codec, contenitori e pubblicazione di flussi tramite API a livello di frame, coprendo scenari come ONVIF e GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Unifica con un'unica interfaccia IMap i servizi geografici di Baidu, AMap, Tencent e Tianditu: include conversione bidirezionale delle coordinate e protezione tramite circuit breaker su più chiavi, così cambiare fornitore non richiede modifiche al codice. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Libreria server di geolocalizzazione IPv4: offline esegue ricerche binarie su una mappa in memoria senza caricare l'intera tabella; online è opzionale e prevede una cache; i file dei dati si aggiornano automaticamente. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Libreria offline di festività cinesi per presenze, pianificazione dei turni e fatturazione: include i calendari storici di festività e giornate lavorative compensate, può calcolare quelli degli anni futuri e comprende il calendario lunare e i ventiquattro termini solari. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Strumenti e prodotti** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Cassetta degli attrezzi offline multipiattaforma per sviluppatori e operatori: riunisce generazione di codice, debug di rete e dispositivi industriali, cifratura e decifratura, espressioni regolari ed elaborazione di testo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Libreria per il controllo dell'ordine di esecuzione dei test xUnit: consente di eseguirli nell'ordine del codice sorgente o di assegnare priorità con l'attributo TestOrder, così i casi che dipendono da un ordine preciso vengono eseguiti come previsto. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host di server proxy: in un unico processo ospita port forwarding NAT, proxy HTTP forward e reverse, può essere installato come servizio di sistema e supporta l'aggiornamento a caldo della configurazione e NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Piattaforma Git self-hosted pronta all'uso: supporta repository pubblici e privati e autorizzazioni a due livelli, per team e singoli utenti; include navigazione del codice, revisione Blame e audit delle operazioni. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Programma di installazione del runtime .NET avviabile da host meno recenti: sceglie automaticamente la versione LTS/STS in base al sistema e la installa in modo silenzioso, coprendo sistemi Windows e Linux obsoleti. | — |

> I badge mostrano il pacchetto NuGet principale di ciascun progetto; per OPC sono mostrati affiancati i pacchetti UA e DA, mentre gli altri pacchetti di tema, estensione e satellite sono elencati nelle rispettive pagine NuGet. Gli altri componenti non elencati nella tabella (estensioni Office, driver di protocollo, skin e altro) sono disponibili nell'[organizzazione NewLifeX](https://github.com/NewLifeX) e su [newlifex.com](https://newlifex.com).

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Fondato nel 2002, il team NewLife si concentra da oltre due decenni sull'ecosistema tecnologico .NET, IoT e AI, guida quasi 100 progetti open source (48 dei quali sono i progetti principali raccolti nella mappa dell'ecosistema) e ha come motto «l'apprendimento non ha anzianità — la padronanza conquista il rispetto».

I progetti open source coprono energia, logistica e consegne, sanità, elettronica automobilistica, controllo industriale, istruzione, commercio elettronico transfrontaliero, gestione aziendale, internet, big data e tecnologie informatiche domestiche cinesi, offrendo a questi settori soluzioni integrate di hardware e software.

I componenti open source sono stati scaricati <!--nuget-total:start-->6.97M<!--nuget-total:end--> volte da NuGet (a livello di intero ecosistema, al 2026-12).

Sito web: https://newlifex.com · Organizzazione open source: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Account ufficiale WeChat: 智能大石头 (scansiona per seguire)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licenza

Questo progetto è rilasciato con licenza [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); il certificato strong-name `newlife.snk` è pubblicato per permetterti di compilare e sostituire le assembly in autonomia, e il codice sorgente può essere modificato e ridistribuito senza obbligo di attribuzione.

> Se questo progetto ti è utile, metti una Star, condividilo con il tuo team o proponi miglioramenti tramite Issue/PR.
