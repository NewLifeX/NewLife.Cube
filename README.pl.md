# NewLife.Cube (魔方) - zamień tabelę bazy danych w działający system administracyjny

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ To tłumaczenie może być nieaktualne; wiążąca jest [wersja angielska README](README.md).

**NewLife.Cube to framework webowy .NET, który zamienia tabelę bazy danych w działający system administracyjny.** Wystarczy podać klasę encji (lub wskazać tabelę), a otrzymasz logowanie, użytkowników, role, menu, uprawnienia na poziomie akcji, strony listy, szczegółów, dodawania, edycji i usuwania, wyszukiwanie, eksport, wykresy, dzienniki audytu, obsługę wielu dzierżawców oraz standardowe Web API. Nie piszesz przy tym żadnego kodu frontendu.

Trzy rzeczy wyróżniają go na tle innych frameworków:

- **Jedna definicja pola, wszystkie strony podążają za nią.** Backend publikuje metadane pól pod `/meta`; każdy skin renderuje z nich listy, formularze, wyszukiwanie i strony szczegółów. Dodaj kolumnę do encji, a interfejs zaktualizuje się sam.
- **Jeden backend, wiele frontendów.** Generacja 3 jest API-first i rozdziela frontend od backendu. Ten sam backend działa z oficjalnym skinem Vue i 10 niezależnymi skinami (React, Angular, Svelte i inne). Zmiana jednego odwołania do pakietu zmienia wygląd.
- **Sprawdzony w produkcji.** Ten sam kod napędza publiczne demo <https://cube.newlifex.com> i centrum użytkownika NewLife <https://sso.newlifex.com>. Warstwa danych obsłużyła pojedynczą tabelę z 10 miliardami wierszy.

**Spis treści**: [Co potrafi](#co-potrafi) · [Zrzuty ekranu](#zrzuty-ekranu) · [Jak używać](#jak-używać) · [Dwie generacje](#dwie-generacje) · [Matryca skinów](#matryca-skinów) · [Centrum użytkownika](#centrum-użytkownika-newlife) · [Dokumentacja](#dokumentacja)

## Co potrafi

| Potrzebujesz | Cube daje Ci |
| --- | --- |
| Backend administracyjny dla swoich tabel | `EntityController<T>`: lista, szczegóły, dodawanie, edycja, usuwanie, usuwanie zbiorcze, wyszukiwanie, eksport, wykresy i dziennik zmian z jednej klasy kontrolera |
| Użytkowników, role i uprawnienia | Wbudowany model użytkowników, ról, menu i uprawnień na poziomie akcji. Pierwszy użytkownik zostaje administratorem |
| Centrum użytkownika lub SSO | Serwer OAuth 2.0, klient/serwer SSO, JWT, logowanie zewnętrzne, MFA oraz weryfikacja e-mail/SMS |
| SaaS dla wielu dzierżawców | Jeden przełącznik do izolacji dzierżawców, menu dzierżawców, pól dzierżawców i przełączania dzierżawcy w czasie działania |
| API dla innych klientów | RESTful CRUD, metadane pól `/meta`, dokumentacja Swagger/Scalar i standardowa koperta `ApiResponse` |
| Duże zbiory danych | ORM XCode z automatycznym fragmentowaniem, rozdzielaniem odczytu i zapisu oraz pamięcią podręczną drugiego poziomu; sprawdzony na pojedynczej tabeli z 10 miliardami wierszy |
| AI | Wbudowany asystent: czat, wypełnianie formularzy, analiza danych i strumieniowanie SSE |
| Wielojęzyczność | Lokalizacja backendu w czasie działania (32 języki) oraz wspólny słownik frontendu w 11 językach (`@newlifex/cube/i18n`); nazwa systemu, menu i pola `/meta` podążają za językiem żądania |
| Dowolny frontend | Oficjalny skin Vue plus 10 niezależnych skinów, wszystkie sterowane tymi samymi metadanymi |

## Zrzuty ekranu

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="Pulpit"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="Logowanie"></a><br><sub>Logowanie · captcha / OAuth / dzierżawca</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="Lista"></a><br><sub>Lista · wyszukiwanie / kolumny / widok wykresu</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="Formularz"></a><br><sub>Formularz · kontrolki sterowane metadanymi</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="Centrum konta"></a><br><sub>Centrum konta · profil i bezpieczeństwo</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="Asystent AI"></a><br><sub>Asystent AI · czat strumieniowy i wypełnianie formularzy</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="Ciemny motyw"></a><br><sub>Ciemny motyw</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="Widok mobilny"></a><br><sub>Układ mobilny</sub></td>
  </tr>
</table>

## Jak używać

### Najpierw uruchom gotowe centrum użytkownika

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

Otwórz adres URL wyświetlony w konsoli i zaloguj się jako `admin/admin`. Pierwszy użytkownik zostaje administratorem. Otrzymasz działające centrum użytkownika z użytkownikami, rolami, menu, uprawnieniami, OAuth/SSO i dziennikami audytu. Projekt nie dodaje żadnych encji, tabel ani kontrolerów demonstracyjnych; uruchomienie od zera pokazuje wyłącznie wbudowane menu **System** i **Zarządzanie Cube**.

### Utwórz własny projekt

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### Dodaj tabelę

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

To cała praca frontendowa. Cube generuje listę, formularz, wyszukiwanie, szczegóły i API na podstawie metadanych encji.

## Dwie generacje

| | Generacja 2 (MVC) | Generacja 3 (API, zalecana) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| Renderowanie | Razor po stronie serwera | SPA z rozdzielonym frontendem |
| Skiny | ACE (domyślny) i Layui; 7 zamrożonych motywów | Oficjalny Vue + 10 niezależnych skinów |
| Najlepsze dla | Istniejących projektów MVC i stron renderowanych po stronie serwera | Nowych projektów, wielu frontendów, urządzeń mobilnych i mini-programów |
| Centrum użytkownika | `CubeSSO` | `UserCenter` |

## Matryca skinów

### Generacja 2 (MVC): ACE i Layui to najczęstsze wybory

| Skin | Stos technologiczny | Lokalizacja | Status |
| --- | --- | --- | --- |
| **ACE** (domyślny) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | Utrzymywany |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | Utrzymywany |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | To repozytorium, osobne pakiety NuGet | Zamrożone: tylko kompilacja, bez nowych funkcji |

### Generacja 3 (API): oficjalny Vue + 10 niezależnych skinów

| Skin | Stos technologiczny | Repozytorium |
| --- | --- | --- |
| **Vue** (oficjalny) | Vue 3 + Element Plus | `NewLife.Cube.Vue` w tym repozytorium |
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

> Wszystkie skiny generacji 3 korzystają z tych samych metadanych backendu i wspólnego pakietu npm `@newlifex/cube`. Wystarczy odwołać się do pakietu (lub projektu) skina, a Cube go wykryje; aktywny skin wybierasz ustawieniem `SpaSkin`. `NewLife.Cube.Vue`, `NewLife.Cube.React`, `NewLife.Cube.ArcoVue` i `NewLife.Cube.Soybean` są już dostępne w NuGet; pozostałe skiny buduje się z ich własnych repozytoriów.

## Centrum użytkownika NewLife

Katalog `UserCenter/` to gotowe do wdrożenia centrum użytkownika zbudowane na generacji 3. Celowo jest cienkim hostem: bez własnych encji, tabel, kontrolerów demonstracyjnych czy modeli testowych — tylko start aplikacji, uwierzytelnianie i wbudowane menu **System** oraz **Zarządzanie Cube**. Dane biznesowe pochodzą z istniejących tabel Cube/SSO, więc uruchomienie od zera daje użytkowników, role, menu, uprawnienia, OAuth/SSO, obsługę wielu dzierżawców i audyt bezpieczeństwa bez migracji danych.

Każde repozytorium skina generacji 3 zawiera ten sam projekt `UserCenter` podłączony do tego skina. Aby zmienić wygląd centrum użytkownika, opublikuj `UserCenter` z tego repozytorium; baza danych, uprawnienia i dane pozostają bez zmian. Dzięki temu jedno centrum użytkownika może obsłużyć 10 skinów bez migracji danych.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

Domyślne logowanie: `admin/admin`; pierwszy użytkownik zostaje administratorem.

## Dema online

| Witryna | Co pokazuje |
| --- | --- |
| <https://cube.newlifex.com> | Demo generacji 3 z oficjalnym skinem Vue |
| <https://sso.newlifex.com> | Centrum użytkownika NewLife (wersja MVC, zastępowana przez `UserCenter`) |
| <https://cube3.newlifex.com> | Dokumentacja API z Swagger i Scalar |

## Obsługiwane platformy

| Element | Zakres |
| --- | --- |
| Docelowe platformy .NET | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| System i procesor | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| Bazy danych | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | 21 scenariuszy testu dymnego dla fundamentu bez MVC, uruchamianych parami JIT/AOT |

## Dokumentacja

- Samouczek Cube: <https://newlifex.com/cube>
- Samouczek XCode: <https://newlifex.com/xcode>
- Samouczek biblioteki podstawowej: <https://newlifex.com/core>
- Wymagania, lista funkcji i architektura (w języku chińskim): [`Doc/`](Doc/)

## Współtworzenie

- Prace frontendowe: najpierw przeczytaj [`Doc/规范/前端.md`](Doc/规范/前端.md).
- Kompilacja i testy: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` oraz `dotnet test XUnitTest -c Release`.
- Nowe zgłoszenia: opisz scenariusz, oczekiwania i sposób reprodukcji; przy tematach wydajności podaj skalę danych.
- Nowe skiny: trzymaj je w osobnym repozytorium z README opisującym kompilację.
- Przed zgłoszeniem upewnij się, że wszystkie docelowe platformy .NET się kompilują.

## Mapa ekosystemu

NewLife to warstwowy ekosystem niezależnie wersjonowanych projektów open source. Poniższa mapa jest udostępniana dosłownie w każdym repozytorium NewLife; każdy projekt zawiera link do swojego repozytorium i głównego pakietu NuGet.

| Projekt | Co robi | Pobrania |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Rejestrowanie logów, konfiguracja, pamięć podręczna, obsługa sieci, serializacja, harmonogram zadań i śledzenie APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Oprogramowanie pośredniczące do danych: pojedyncze tabele w skali dziesiątek miliardów wierszy, automatyczne fragmentowanie, rozdzielenie odczytu i zapisu, ponad 10 baz danych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Wydajna biblioteka sieciowa: 1,77 mln pps / 14,5 Gbps na jednej maszynie (TCP 1KB, 2026-10), 4 mln długotrwałych połączeń TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Komunikacja protokołami i framework RPC dla aplikacji klient/serwer oraz urządzeń IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Instaluje aplikacje .NET jako demony systemowe: usługi Windows i systemd w Linuksie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Szablony projektów `dotnet new` dla projektów konsolowych, web, API, usług, danych i IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dane i komunikacja** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klient Redis z opóźnieniem w mikrosekundach, milionami operacji na sekundę i wbudowanymi kolejkami komunikatów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | W pełni zarządzany klient RocketMQ dla Apache RocketMQ i Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Klient i serwer MQTT, w tym łączność z Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybrydowa baza danych w C#: wbudowana lub sieciowa, relacyjna, szeregów czasowych, kolejka komunikatów i KV w jednym. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Sterownik MySql i warstwa pomocnicza zbudowana na stosie danych NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | W pełni zarządzany sterownik ADO.NET do TDengine z transportem REST, WebSocket i natywnym RPC, bez zależności natywnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Czysty sterownik ADO.NET Presto/Trino w C# bez zależności innych firm, z integracją z ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web i systemy rozproszone** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Framework do szybkiego budowania platform administracyjnych: uprawnienia, SSO, serwer OAuth i szkielet CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Rozdzielony przykład frontendu dla Cube: backend WebAPI z dokumentacją Swagger oraz klienci React, Vue i Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Rozproszona platforma usług: zarządzanie węzłami, APM, centrum konfiguracji, rejestr usług i centrum wydań. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platforma do rozproszonych zadań i planowania danych w czasie rzeczywistym z fragmentowaniem, ponowieniami i uzupełnianiem zaległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI i wizja** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Ujednolicony klient dla 46 dostawców LLM oraz ChatAI — gotowa do uruchomienia aplikacja czatu webowego. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | W pełni zarządzany fundament przetwarzania obrazu: model pikseli, kontrakty kodeków, rysowanie i metadane bez zależności natywnych. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algorytmy wizji komputerowej: OCR, kody kreskowe, wykrywanie obiektów i rozpoznawanie twarzy na bazie NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Uczenie maszynowe na danych tabelarycznych dla .NET: zamień tabele baz danych i arkusze Excel w gotowe do wdrożenia modele prognozowania i klasyfikacji. | — |
| **Przemysł i IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Standardowa biblioteka IoT definiująca kontrakty protokołów i abstrakcje urządzeń. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Implementacja Modbus TCP/RTU/ASCII na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protokół sterowników Siemens PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protokół sterowników Omron PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protokół sterowników Mitsubishi Melsec PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Sterownik komunikacji ze sterownikami Schneider zbudowany na Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Klient OPC do dostępu do danych przemysłowych. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stos protokołów automatyki budynkowej BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protokół LoRaWAN o małym zużyciu energii do łączności IoT na duże odległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lekka platforma IoT open source z zarządzaniem bramami i urządzeniami. | — |
| **Telematyka pojazdów** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protokół pozycjonowania pojazdów JT/T 808: ponad 70 typów treści komunikatów, wersje 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokół platforma-platforma JT/T 809 dla organów transportu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Wideo pokładowe JT/T 1078: parsowanie RTP, remuksowanie do FLV/fMP4 i transmisja strumieniowa na żywo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponenty domenowe** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Jeden pakiet dla Excel, Word, PPT, PDF i ponad 15 formatów dokumentów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Wieloplatformowe audio: kodeki, wejście/wyjście urządzeń, DSP, kontenery i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Kodeki wideo, formaty kontenerów, przetwarzanie klatek i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Ujednolicony interfejs dla Baidu, AMap, Tencent i Tianditu z geokodowaniem i konwersją współrzędnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolokalizacja IPv4 z bazą danych offline mapowaną w pamięci i zapasowym interfejsem API online. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Biblioteka rozpoznawania chińskich świąt i dni roboczych wyrównawczych z wbudowanymi danymi rocznymi i obsługą świąt księżycowych, w pełni offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Narzędzia i produkty** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Zestaw narzędzi dla programistów: sieć, port szeregowy, kryptografia, wyrażenia regularne, Modbus i MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Rozszerzenia testów jednostkowych: klasy bazowe testów, testy sterowane danymi i pomocniki wstrzykiwania zależności. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Samodzielnie hostowany system zarządzania kodem źródłowym Git. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Automatycznie instaluje pasujące środowisko uruchomieniowe .NET, gdy zostanie uruchomiony ze starszego hosta. | — |

> Odznaki pokazują główny pakiet każdego projektu; pakiety motywów, rozszerzeń i satelitarne są wymienione na ich stronach NuGet. Ponad 30 pakietów niewymienionych tutaj (FTP, rozszerzenia Office, sterowniki protokołów i inne) jest dostępnych w [organizacji NewLifeX](https://github.com/NewLifeX) i na [newlifex.com](https://newlifex.com).

## Zespół

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Zespół NewLife, założony w 2002 roku, od ponad dwóch dekad działa w ekosystemie .NET i IoT, utrzymuje blisko 100 projektów open source (44 z nich to projekty kluczowe dla tej mapy) i dostarcza zintegrowane rozwiązania sprzętowo-programowe dla branż energetycznej, logistycznej, ochrony zdrowia, sterowania przemysłowego i internetowej. Kierujemy się motto „nauka nie ma starszeństwa — mistrzostwo budzi szacunek”.

Komponenty open source zostały pobrane z NuGet <!--nuget-total:start-->6.48M<!--nuget-total:end--> razy (w całym ekosystemie, stan na 2026-10).

Strona internetowa: https://newlifex.com · Organizacja open source: https://github.com/NewLifeX

<details>
<summary>Oficjalne konto WeChat: 智能大石头 (zeskanuj, aby obserwować)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licencja

Ten projekt jest objęty licencją [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); certyfikat silnej nazwy `newlife.snk` jest publikowany, abyś mógł samodzielnie kompilować i zastępować zestawy, a kod źródłowy może być modyfikowany i redystrybuowany bez podawania autorstwa.

> Jeśli ten projekt jest dla Ciebie pomocny, zostaw gwiazdkę, udostępnij go swojemu zespołowi lub zgłoś sugestie ulepszeń przez Issue/PR.
