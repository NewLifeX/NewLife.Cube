# NewLife.Cube (魔方) - mengubah tabel basis data menjadi sistem admin yang siap pakai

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ Terjemahan ini mungkin sudah usang; acuan resminya adalah [English README](README.md).

**NewLife.Cube adalah kerangka web .NET yang mengubah tabel basis data menjadi sistem administrasi yang siap pakai.** Cukup berikan kelas entitas (atau arahkan ke sebuah tabel); Anda langsung mendapatkan login, pengguna, peran, menu, izin per aksi, halaman daftar/detail/tambah/ubah/hapus, pencarian, ekspor, diagram, log audit, multi-tenant, dan Web API standar. Anda tidak perlu menulis kode front-end.

Tiga hal membuatnya berbeda:

- **Satu definisi field, semua halaman mengikuti.** Backend menerbitkan metadata field di `/meta`; setiap skin merender daftar, formulir, pencarian, dan halaman detail dari metadata itu. Tambahkan satu kolom ke entitas, dan UI ikut berubah dengan sendirinya.
- **Satu backend, banyak front-end.** Generasi 3 mengutamakan API dan memisahkan front-end. Backend yang sama bekerja dengan skin Vue resmi dan 10 skin independen (React, Angular, Svelte, dan lainnya). Cukup ubah satu referensi paket untuk mengganti tampilan.
- **Terbukti di produksi.** Kode yang sama menjalankan demo publik <https://cube.newlifex.com> dan pusat pengguna NewLife <https://sso.newlifex.com>. Lapisan data telah menangani satu tabel berisi 10 miliar baris.

**Isi**: [Apa yang bisa dilakukannya](#apa-yang-bisa-dilakukannya) · [Tangkapan layar](#tangkapan-layar) · [Cara menggunakan](#cara-menggunakan) · [Dua generasi](#dua-generasi) · [Matriks skin](#matriks-skin) · [Pusat pengguna](#pusat-pengguna-newlife) · [Dokumentasi](#dokumentasi)

## Apa yang bisa dilakukannya

| Anda butuhkan | Cube menyediakan |
| --- | --- |
| Backend admin untuk tabel Anda | `EntityController<T>`: daftar, detail, tambah, ubah, hapus, hapus massal, pencarian, ekspor, diagram, dan log perubahan, semuanya dari satu kelas controller |
| Pengguna, peran, dan izin | Model izin pengguna/peran/menu/aksi bawaan. Pengguna pertama menjadi administrator |
| Pusat pengguna atau SSO | Server OAuth 2.0, klien/server SSO, JWT, login eksternal, MFA, serta verifikasi email/SMS |
| SaaS multi-tenant | Satu sakelar untuk isolasi tenant, menu tenant, field tenant, dan pergantian tenant saat runtime |
| API untuk klien lain | CRUD RESTful, metadata field `/meta`, dokumentasi Swagger/Scalar, dan envelope `ApiResponse` standar |
| Data besar | XCode ORM dengan sharding otomatis, pemisahan baca/tulis, dan cache tingkat kedua; terbukti dengan satu tabel 10 miliar baris |
| AI | Asisten bawaan: obrolan, pengisian formulir, wawasan data, dan streaming SSE |
| Multibahasa | Lokalisasi runtime backend (32 locale) plus kamus front-end bersama untuk 11 bahasa (`@newlifex/cube/i18n`); nama sistem, menu, dan field `/meta` mengikuti bahasa permintaan |
| Front-end apa pun | Skin Vue resmi plus 10 skin independen, semuanya digerakkan oleh metadata yang sama |

## Tangkapan layar

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="Ruang kerja"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="Masuk"></a><br><sub>Masuk · captcha / OAuth / tenant</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="Daftar"></a><br><sub>Daftar · pencarian / kolom / tampilan diagram</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="Formulir"></a><br><sub>Formulir · kontrol berbasis metadata</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="Pusat akun"></a><br><sub>Pusat akun · profil & keamanan</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="Asisten AI"></a><br><sub>Asisten AI · obrolan streaming & pengisian formulir</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="Tema gelap"></a><br><sub>Tema gelap</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="Seluler"></a><br><sub>Tata letak seluler</sub></td>
  </tr>
</table>

## Cara menggunakan

### Jalankan pusat pengguna yang sudah jadi terlebih dahulu

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

Buka URL yang tercetak di konsol lalu masuk dengan `admin/admin`. Pengguna pertama menjadi administrator. Anda mendapatkan pusat pengguna yang siap pakai dengan pengguna, peran, menu, izin, OAuth/SSO, dan log audit. Proyek ini tidak menambahkan entitas, tabel, atau controller demo; menjalankannya dari awal hanya menampilkan menu **Sistem** dan **Manajemen Cube** bawaan.

### Buat proyek Anda sendiri

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### Tambahkan sebuah tabel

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

Itu saja pekerjaan front-end-nya. Cube menghasilkan daftar, formulir, pencarian, detail, dan API dari metadata entitas.

## Dua generasi

| | Generasi 2 (MVC) | Generasi 3 (API, direkomendasikan) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| Rendering | Razor sisi server | SPA dengan front-end terpisah |
| Skin | ACE (default) dan Layui; 7 tema dibekukan | Vue resmi + 10 skin independen |
| Paling cocok untuk | Proyek MVC yang ada dan halaman yang dirender server | Proyek baru, banyak front-end, seluler, dan mini-program |
| Pusat pengguna | `CubeSSO` | `UserCenter` |

## Matriks skin

### Generasi 2 (MVC): ACE dan Layui adalah pilihan umum

| Skin | Stack | Lokasi | Status |
| --- | --- | --- | --- |
| **ACE** (default) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | Dipelihara |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | Dipelihara |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | Repositori ini, paket NuGet terpisah | Dibekukan: hanya dikompilasi, tanpa fitur baru |

### Generasi 3 (API): Vue resmi + 10 skin independen

| Skin | Stack | Repository |
| --- | --- | --- |
| **Vue** (resmi) | Vue 3 + Element Plus | `NewLife.Cube.Vue` di repositori ini |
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

> Semua skin generasi 3 memakai metadata backend yang sama dan paket npm bersama `@newlifex/cube`. Referensikan paket skin (atau proyek) dan Cube akan menemukannya; pilih skin aktif dengan pengaturan `SpaSkin`. `NewLife.Cube.Vue`, `NewLife.Cube.React`, `NewLife.Cube.ArcoVue`, dan `NewLife.Cube.Soybean` sudah tersedia di NuGet; skin lainnya dibangun dari repositorinya masing-masing.

## Pusat pengguna NewLife

`UserCenter/` adalah pusat pengguna yang dapat di-deploy yang dibangun di atas generasi 3. Proyek ini sengaja dibuat sebagai host tipis: tanpa entitas, tabel, controller demo, atau model uji kustom — hanya startup, autentikasi, dan menu **Sistem** serta **Manajemen Cube** bawaan. Data bisnis berasal dari tabel Cube/SSO yang sudah ada, sehingga menjalankannya dari awal langsung memberi Anda pengguna, peran, menu, izin, OAuth/SSO, multi-tenant, dan audit keamanan tanpa migrasi data.

Setiap repositori skin generasi 3 menyertakan proyek `UserCenter` yang sama, terhubung ke skin tersebut. Untuk mengubah tampilan pusat pengguna Anda, publikasikan `UserCenter` dari repositori itu; basis data, izin, dan data tetap sama. Begitulah cara satu pusat pengguna dapat berganti 10 skin tanpa migrasi data.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

Login default: `admin/admin`; pengguna pertama menjadi administrator.

## Demo online

| Situs | Yang ditampilkan |
| --- | --- |
| <https://cube.newlifex.com> | Demo generasi 3 dengan skin Vue resmi |
| <https://sso.newlifex.com> | Pusat pengguna NewLife (edisi MVC, sedang digantikan oleh `UserCenter`) |
| <https://cube3.newlifex.com> | Dokumentasi API dengan Swagger dan Scalar |

## Dukungan platform

| Item | Cakupan |
| --- | --- |
| Kerangka kerja target | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| OS dan CPU | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| Basis data | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | 21 skenario smoke untuk fondasi non-MVC, dijalankan sebagai pasangan JIT/AOT |

## Dokumentasi

- Tutorial Cube: <https://newlifex.com/cube>
- Tutorial XCode: <https://newlifex.com/xcode>
- Tutorial pustaka inti: <https://newlifex.com/core>
- Persyaratan, daftar fitur, dan arsitektur (Tionghoa): [`Doc/`](Doc/)

## Berkontribusi

- Pekerjaan front-end: baca [`Doc/规范/前端.md`](Doc/规范/前端.md) terlebih dahulu.
- Build dan pengujian: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` dan `dotnet test XUnitTest -c Release`.
- Issue baru: jelaskan skenario, harapan, dan cara reproduksi; sertakan skala data untuk topik performa.
- Skin baru: simpan di repositori terpisah dengan README yang menjelaskan cara build.
- Pastikan semua target framework dapat dikompilasi sebelum mengirimkan.

## Peta Ekosistem

Ekosistem NewLife disusun berlapis berdasarkan dependensi; setiap proyek memiliki versi dan jadwal rilis yang independen. Peta di bawah ini sama persis di semua repositori NewLife; setiap proyek menautkan ke repositori kode dan paket NuGet yang sesuai.

| Proyek | Fungsinya | Unduhan |
| --- | --- | --- |
| **Fondasi** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Pustaka inti fondasi ekosistem NewLife: menyatukan logging, konfigurasi, caching, jaringan, serialisasi, penjadwalan, dan tracing APM, dengan performa tinggi serta alokasi rendah. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware data .NET berperforma tinggi: mendukung tabel tunggal berskala puluhan miliar baris melalui cache bertingkat, sharding tabel dan basis data otomatis, serta kueri bertipe kuat; kompatibel dengan puluhan basis data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Pustaka komunikasi jaringan .NET berperforma tinggi yang mendukung protokol TCP/UDP dan SRMP, dengan hasil pengukuran pada satu mesin sebesar 1,77 juta pps dan 4 juta koneksi berumur panjang. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Kerangka komunikasi jarak jauh .NET yang terpadu: menangani RPC, push streaming, pengiriman perintah perangkat, dan pembaruan otomatis melalui SRMP, HTTP, dan WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Kerangka layanan lintas platform untuk aplikasi .NET yang berjalan lama: memasang program sebagai layanan sistem serta menyediakan operasi mulai dan berhenti, pemantauan, restart, dan pemulihan mandiri secara terpadu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Kumpulan templat dotnet new untuk proyek NewLife: mencakup panel admin, WebApi, lapisan data, tugas latar belakang, daemon sistem, dan layanan jaringan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Penyimpanan Data & Pesan** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klien Redis .NET berperforma tinggi: latensi mikrodetik, connection pool dan antrean pesan bawaan, serta mendukung Redis di Alibaba Cloud, Tencent Cloud, dan Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Klien RocketMQ .NET yang sepenuhnya managed: mendukung akses melalui protokol Remoting dan gRPC, tanpa dependensi pihak ketiga, serta kompatibel dengan Apache RocketMQ dan berbagai layanan antrean pesan cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Implementasi protokol MQTT tanpa dependensi pihak ketiga: satu paket menyediakan klien dan broker, mencakup versi 3.1 hingga 5.0, dengan klaster, bridge, dan mesin aturan bawaan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Basis data hibrida berbasis C# murni: berjalan dalam mode tertanam atau jaringan, dengan satu mesin yang menyatukan penyimpanan relasional, deret waktu, antrean pesan, dan key-value; backup serta migrasi cukup dengan menyalin folder. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Driver MySQL ADO.NET berbasis C# murni tanpa dependensi pihak ketiga: meningkatkan throughput melalui penulisan batch berpipeline dan asinkron menyeluruh, serta mendukung XCode dan EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Driver TDengine ADO.NET berbasis C# murni: memilih REST, WebSocket, atau RPC native secara otomatis berdasarkan alamat; dua protokol pertama tidak memerlukan pustaka dinamis lokal. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Driver ADO.NET berbasis C# murni tanpa dependensi pihak ketiga: satu paket kompatibel dengan PrestoDB dan Trino, mengutamakan XCode, serta mendukung EF Core/EF6 mode baca-saja. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & Terdistribusi** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Infrastruktur dasar pengembangan panel admin cepat untuk .NET: cukup mendefinisikan entitas untuk memperoleh panel admin dengan izin pengguna dan API standar, lengkap dengan SSO, server OAuth, dan kemampuan multi-tenant bawaan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Skin front-end Cube berbasis Vue 3 + Element Plus: setelah backend mendefinisikan controller dan metadata bidang, halaman CRUD siap pakai langsung tersedia; mendukung override parsial dan perakitan micro-frontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Skin front-end Cube berbasis React 19 + Ant Design 6: menghasilkan daftar dan formulir dari metadata bidang backend; cukup mereferensikan paket bersama NewLife.Cube untuk mendapatkan panel admin lengkap. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Menyatukan registrasi dan penemuan layanan, konfigurasi, pemantauan, rilis, dan gateway aplikasi terdistribusi dalam satu platform; aplikasi cukup menambahkan dua baris kode dan memasang satu agen di setiap node untuk terhubung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform penjadwalan tugas terdistribusi dan komputasi data real-time berbasis .NET murni: memecah tugas besar menjadi shard paralel, otomatis mencoba ulang saat gagal, dan bisnis cukup menulis satu Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, Antarmuka & Visi** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Pustaka dasar AI sumber terbuka untuk .NET: terhubung ke 47 penyedia layanan model melalui antarmuka IChatClient yang terpadu, serta menyediakan pemanggilan fungsi, MCP, multimodal, dan kemampuan multi-agen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Sistem percakapan Web standar sumber terbuka dan gateway AI yang dibangun di atas NewLife.AI: menyediakan percakapan multimodel, pengelolaan skill dan penggunaan, serta dapat diterapkan secara mandiri atau disematkan ke ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Pustaka dasar pencitraan .NET yang sepenuhnya managed: dapat melakukan encode/decode berbagai format, pemrosesan piksel, dan rendering 2D tanpa komponen grafis sistem, serta mendukung NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Kerangka antarmuka lintas platform untuk HMI kontrol industri, panel pemantauan, dan perkantoran berbasis inovasi teknologi informasi domestik: menyediakan pohon antarmuka, tata letak, gaya, dan perutean input dalam implementasi managed sepenuhnya, mengutamakan jembatan native dan menggunakan penggambaran sendiri sebagai cadangan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Pustaka pemahaman visual untuk .NET: mengubah piksel menjadi hasil teks, kode batang, objek, dan wajah yang dapat dicari serta dijadikan dasar keputusan, dengan mesin pengenalan yang dapat diganti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Pustaka pembelajaran mesin untuk data tabular dan data streaming di .NET: mengubah tabel bisnis menjadi model siap diterapkan melalui empat langkah, yaitu ambil data, latih, simpan, dan prediksi, serta menggunakan kembali hasil pelatihan eksternal melalui ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industri & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Pustaka standar IoT: mendefinisikan antarmuka driver, model perangkat, dan kontrak transport yang terpadu, memisahkan platform IoT dari driver perangkat keras, serta menyediakan driver umum seperti serial, TCP, dan HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Pustaka protokol Modbus untuk lapangan industri: menyediakan sisi master dan slave, mencakup 19 kode fungsi dan transport TCP/UDP/RTU/ASCII, serta mendukung akuisisi batch dengan menggabungkan alamat berurutan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Pustaka protokol Siemens S7: mengakses seri S7-200 hingga S7-1500 dan lainnya secara sepenuhnya managed, mendukung baca/tulis DB dan area input/output, dengan simulator PLC bawaan, serta dapat digunakan sebagai driver standar IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Pustaka protokol PLC Omron: mendukung FINS/TCP, FINS/UDP, dan HostLink untuk model jaringan maupun serial; tanpa dependensi pihak ketiga, menyediakan baca/tulis area memori dan pemantauan perangkat. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Pustaka komunikasi PLC Mitsubishi: menggunakan FxLinks serial serta frame Ethernet MC dan SLMP untuk mencakup seri FX, Q, iQ-R, dan lainnya; sepenuhnya managed dan tidak bergantung pada pustaka berlisensi komersial. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Driver komunikasi PLC Schneider: berbasis Modbus TCP, mengurai alamat native seperti %MW, %M, %I, dan %QW; baca/tulis bergaya tag dan konversi tipe otomatis menyembunyikan detail protokol. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Driver protokol OPC UA dan OPC DA: menyatukan kedua jenis server OPC ke dalam antarmuka baca/tulis tag IoT yang terpadu, mengembalikan hasil dengan kode kualitas dan stempel waktu untuk kontrol proses dan akuisisi data manufaktur. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Tumpukan protokol otomasi gedung BACnet/IP: implementasi sepenuhnya managed untuk penemuan perangkat, baca/tulis properti, langganan perubahan COV, dan penanganan alarm; tersedia klien dan server serta dapat digunakan sebagai driver platform IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Tumpukan lengkap server jaringan dan aplikasi LoRaWAN: diimplementasikan dalam C# murni, terhubung ke gateway Semtech, serta menangani join jaringan OTAA/ABP, penjadwalan downlink Class A/C, dan persistensi data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Platform IoT ringan dan gateway edge: sisi southbound mengumpulkan data perangkat melalui driver NewLife.IoT, sedangkan sisi northbound melaporkan data dan mengirimkan kontrol melalui HTTP/MQTT; dapat dijadikan kerangka untuk platform kustom. | — |
| **Telematika Kendaraan** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Rantai lengkap penentuan posisi dan pemantauan kendaraan JT/T 808: mencakup protokol versi 2011/2013/2019 dan 70+ badan pesan, dilengkapi gateway TCP, manajemen Web, serta layanan konsumsi data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokol interkoneksi platform standar JT/T 809: menyediakan klien dan server untuk platform pengawasan transportasi tingkat atas dan bawah, mendukung enkripsi tautan, serta mencakup pesan bisnis versi 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protokol video dalam kendaraan JT/T 1078: mengurai RTP dan melakukan remuxing ke FLV/fMP4, menyediakan akses TCP/UDP, siaran langsung HTTP/WebSocket, dan pemutaran ulang rekaman. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponen Domain** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Pustaka dokumen kantor sumber terbuka untuk .NET: membaca dan menulis format Excel, Word, PPT, PDF, dan lainnya secara terpadu tanpa dependensi eksternal, serta menyediakan snapshot struktur dan patch anchor untuk penyuntingan oleh AI. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Pustaka pemrosesan audio lintas platform untuk .NET: mengutamakan implementasi sepenuhnya managed untuk codec, DSP, pemrosesan awal suara, serta baca/tulis kontainer, dengan rantai sinyal yang dapat dikombinasikan secara bebas. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Pustaka video .NET untuk pemantauan IoT dan media streaming real-time: menyusun codec, kontainer, dan pengiriman stream melalui API tingkat frame, mencakup skenario video seperti ONVIF dan GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Menyatukan layanan geografis seperti Baidu, AMap, Tencent, dan Tianditu melalui satu antarmuka IMap, dengan konversi koordinat timbal balik dan pemutus sirkuit multi-key bawaan; bisnis dapat berganti vendor tanpa mengubah kode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Pustaka geolokasi IPv4 untuk sisi server: mode offline menggunakan pencarian biner atas data memory-mapped agar seluruh tabel tidak perlu dimuat, mode online tersedia sebagai opsi dengan cache, dan berkas data diperbarui secara otomatis. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Pustaka hari libur Tiongkok offline untuk absensi, penjadwalan kerja, dan perhitungan biaya: memuat jadwal libur dan hari kerja pengganti untuk berbagai tahun, dapat digunakan untuk memperkirakan tahun-tahun mendatang, serta dilengkapi kalender lunar dan 24 solar terms. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Perkakas & Produk** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Kotak perangkat lintas platform offline untuk pengembang dan operasi: mengintegrasikan pembuatan kode, debugging jaringan dan perangkat industri, enkripsi/dekripsi, regex, pemrosesan teks, dan kemampuan umum lainnya. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Pustaka pengendali urutan eksekusi pengujian xUnit: mendukung eksekusi sesuai urutan kode sumber atau penentuan prioritas melalui atribut TestOrder, sehingga kasus uji yang memiliki ketergantungan urutan berjalan sesuai harapan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host server proxy: satu proses menghosting penerusan port NAT serta proxy HTTP maju dan balik secara bersamaan; dapat dipasang sebagai layanan sistem, mendukung hot reload konfigurasi dan NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Platform Git yang dihosting sendiri dan siap pakai: mendukung repositori publik dan privat dengan izin dua tingkat untuk tim dan perorangan, serta dilengkapi penelusuran kode, peninjauan Blame, dan audit operasi bawaan. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Penginstal runtime .NET yang dapat dijalankan dari host versi lama: memilih versi LTS/STS secara otomatis sesuai sistem dan memasangnya secara senyap, mencakup Windows dan Linux versi lama. | — |

> Lencana menampilkan paket NuGet utama setiap proyek; OPC menampilkan paket UA dan DA secara berdampingan, sedangkan paket tema, ekstensi, dan satelit lainnya tersedia di halaman NuGet masing-masing. Komponen lain yang tidak tercantum dalam tabel (ekstensi Office, berbagai driver protokol, skin, dan lainnya) tersedia di [Organisasi NewLifeX](https://github.com/NewLifeX) dan [newlifex.com](https://newlifex.com).

## Tim

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Tim NewLife didirikan pada tahun 2002 dan selama lebih dari dua dekade berfokus pada ekosistem teknologi .NET, IoT, dan AI. Tim ini memimpin hampir 100 proyek sumber terbuka (peta ekosistem mencakup 48 proyek utama) dan menjunjung semboyan "belajar tidak mengenal senioritas — penguasaan yang mendatangkan rasa hormat".

Proyek sumber terbuka mencakup sektor ketenagalistrikan, logistik dan pengiriman ekspres, kesehatan, elektronik otomotif, kontrol industri, pendidikan, e-commerce lintas negara, manajemen perusahaan, internet, data besar, dan inovasi teknologi informasi domestik, serta menyediakan solusi terpadu perangkat lunak dan perangkat keras bagi sektor-sektor tersebut.

Komponen sumber terbuka telah diunduh <!--nuget-total:start-->6.97M<!--nuget-total:end--> kali dari NuGet (seluruh ekosistem, per 2026-12).

Situs web: https://newlifex.com · Organisasi sumber terbuka: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Akun Resmi WeChat: 智能大石头 (pindai untuk mengikuti)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisensi

Proyek ini dilisensikan di bawah [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); sertifikat strong-name `newlife.snk` dipublikasikan agar Anda dapat membangun dan mengganti assembly sendiri, dan kode sumber boleh diubah serta didistribusikan ulang tanpa atribusi.

> Jika proyek ini bermanfaat bagi Anda, silakan beri Star, bagikan ke tim Anda, atau berikan saran perbaikan melalui Issue/PR.
