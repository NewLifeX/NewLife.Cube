# NewLife.Cube (魔方) - bir veritabanı tablosunu çalışan bir yönetim sistemine dönüştürün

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ Bu çeviri, yapısı dahil olmak üzere güncelliğini yitirmiş olabilir; geçerli olan [İngilizce README](README.md) sürümüdür.

**NewLife.Cube, bir veritabanı tablosunu çalışan bir yönetim sistemine dönüştüren .NET web çerçevesidir.** Ona bir varlık sınıfı verin (veya bir tabloyu işaret edin); size oturum açma, kullanıcılar, roller, menüler, eylem düzeyinde izinler, liste/detay/ekleme/düzenleme/silme sayfaları, arama, dışa aktarma, grafikler, denetim günlükleri, çok kiracılılık ve standart bir Web API sunar. Ön uç kodu yazmazsınız.

Üç şey onu farklı kılar:

- **Bir kez tanımlanan alan, tüm sayfalara yansır.** Arka uç, alan meta verilerini `/meta` adresinde yayımlar; her kaplama listeleri, formları, aramayı ve detay sayfalarını buradan oluşturur. Varlığa bir sütun ekleyin, arayüz kendiliğinden güncellenir.
- **Tek arka uç, çok sayıda ön uç.** 3. nesil API önceliklidir ve ön ucu ayrı tutar. Aynı arka uç, resmi Vue kaplaması ve 10 bağımsız kaplamayla (React, Angular, Svelte ve daha fazlası) çalışır. Görünümü değiştirmek için tek bir paket başvurusunu değiştirin.
- **Üretimde kanıtlanmış.** Aynı kod, herkese açık demo <https://cube.newlifex.com> ve NewLife kullanıcı merkezi <https://sso.newlifex.com> sitelerini çalıştırır. Veri katmanı 10 milyar satırlık tek bir tabloyu işledi.

**İçindekiler**: [Neler yapabilir](#neler-yapabilir) · [Ekran görüntüleri](#ekran-görüntüleri) · [Nasıl kullanılır](#nasıl-kullanılır) · [Nesiller](#nesiller) · [Kaplama matrisi](#kaplama-matrisi) · [Kullanıcı merkezi](#newlife-kullanıcı-merkezi) · [Belgeler](#belgeler)

## Neler yapabilir

| Neye ihtiyacınız var | Cube size ne verir |
| --- | --- |
| Tablolarınız için bir yönetim arka ucu | `EntityController<T>`: tek bir denetleyici sınıfından liste, detay, ekleme, düzenleme, silme, toplu silme, arama, dışa aktarma, grafikler ve değişiklik günlüğü |
| Kullanıcılar, roller ve izinler | Yerleşik kullanıcı/rol/menü/eylem izin modeli. İlk kullanıcı yönetici olur |
| Bir kullanıcı merkezi veya SSO | OAuth 2.0 sunucusu, SSO istemcisi/sunucusu, JWT, harici oturum açma, MFA ve e-posta/SMS doğrulaması |
| Çok kiracılı SaaS | Kiracı yalıtımı, kiracı menüleri, kiracı alanları ve çalışma zamanında kiracı değiştirme için tek anahtar |
| Diğer istemciler için API'ler | RESTful CRUD, `/meta` alan meta verileri, Swagger/Scalar belgeleri ve standart `ApiResponse` zarfı |
| Büyük veri | Otomatik parçalama, okuma-yazma ayrımı ve ikinci düzey önbellek sunan XCode ORM; tek bir 10 milyar satırlık tabloyla kanıtlanmıştır |
| Yapay zeka | Yerleşik asistan: sohbet, form doldurma, veri içgörüsü ve SSE akışı |
| Çok dilli | Arka uçta çalışma zamanı yerelleştirmesi (32 yerel ayar) ve paylaşılan 11 dilli ön uç sözlüğü (`@newlifex/cube/i18n`); sistem adı, menüler ve `/meta` alanları isteğin dilini izler |
| Herhangi bir ön uç | Resmi Vue kaplaması ve 10 bağımsız kaplama; hepsi aynı meta verilerle çalışır |

## Ekran görüntüleri

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="Çalışma alanı"></a>
</p>
<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="Oturum açma"></a><br><sub>Oturum açma · captcha / OAuth / kiracı</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="Liste"></a><br><sub>Liste · arama / sütunlar / grafik görünümü</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="Form"></a><br><sub>Form · meta veri odaklı denetimler</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="Hesap merkezi"></a><br><sub>Hesap merkezi · profil ve güvenlik</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="Yapay zeka asistanı"></a><br><sub>Yapay zeka asistanı · akış sohbeti ve form doldurma</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="Koyu tema"></a><br><sub>Koyu tema</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="Mobil"></a><br><sub>Mobil düzen</sub></td>
  </tr>
</table>

## Nasıl kullanılır

### Önce hazır kullanıcı merkezini çalıştırın

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

Konsolda yazdırılan URL'yi açın ve `admin/admin` ile oturum açın. İlk kullanıcı yönetici olur. Kullanıcılar, roller, menüler, izinler, OAuth/SSO ve denetim günlükleriyle çalışan bir kullanıcı merkezi elde edersiniz. Proje hiçbir varlık, tablo veya demo denetleyicisi eklemez; yeni bir çalıştırma yalnızca yerleşik **Sistem** ve **Cube yönetimi** menülerini gösterir.

### Kendi projenizi oluşturun

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### Bir tablo ekleyin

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

Tüm ön uç işi bundan ibarettir. Cube; listeyi, formu, aramayı, detayı ve API'yi varlık meta verilerinden üretir.

## Nesiller

| | 2. Nesil (MVC) | 3. Nesil (API, önerilen) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| Oluşturma | Sunucu tarafı Razor | Ön uçtan ayrılmış SPA |
| Kaplamalar | ACE (varsayılan) ve Layui; 7 dondurulmuş tema | Resmi Vue + 10 bağımsız kaplama |
| En uygun olduğu yer | Mevcut MVC projeleri ve sunucu tarafında işlenen sayfalar | Yeni projeler, birden çok ön uç, mobil ve mini programlar |
| Kullanıcı merkezi | `CubeSSO` | `UserCenter` |

## Kaplama matrisi

### 2. Nesil (MVC): ACE ve Layui yaygın seçeneklerdir

| Kaplama | Yığın | Konum | Durum |
| --- | --- | --- | --- |
| **ACE** (varsayılan) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | Sürdürülüyor |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | Sürdürülüyor |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | Bu depo, ayrı NuGet paketleri | Dondurulmuş: yalnızca derlenir, yeni özellik eklenmez |

### 3. Nesil (API): resmi Vue + 10 bağımsız kaplama

| Kaplama | Yığın | Depo |
| --- | --- | --- |
| **Vue** (resmi) | Vue 3 + Element Plus | `NewLife.Cube.Vue` bu depoda |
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

> 3. nesil kaplamaların tümü aynı arka uç meta verilerini ve paylaşılan `@newlifex/cube` npm paketini kullanır. Bir kaplama paketine (veya projesine) başvurun; Cube onu bulur. Etkin kaplamayı `SpaSkin` ayarıyla seçin. `NewLife.Cube.Vue`, `NewLife.Cube.React`, `NewLife.Cube.ArcoVue` ve `NewLife.Cube.Soybean` zaten NuGet'te; diğer kaplamalar kendi depolarından derlenir.

## NewLife kullanıcı merkezi

`UserCenter/`, 3. nesil üzerine kurulu, dağıtılabilir bir kullanıcı merkezidir. Bilinçli olarak ince bir barındırıcıdır: özel varlık, tablo, demo denetleyicisi veya test modeli yoktur — yalnızca başlatma, kimlik doğrulama ve yerleşik **Sistem** ile **Cube yönetimi** menüleri vardır. İş verileri mevcut Cube/SSO tablolarından gelir; bu nedenle yeni bir çalıştırma, veri geçişi olmadan kullanıcı, rol, menü, izin, OAuth/SSO, çok kiracılılık ve güvenlik denetimi sunar.

Her 3. nesil kaplama deposu, o kaplamaya bağlanmış aynı `UserCenter` projesini içerir. Kullanıcı merkezinizin görünümünü değiştirmek için o deponun `UserCenter` projesini yayımlayın; veritabanı, izinler ve veriler aynı kalır. Tek bir kullanıcı merkezinin veri geçişi olmadan 10 kaplamayı değiştirebilmesi bu şekilde mümkündür.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

Varsayılan oturum açma: `admin/admin`; ilk kullanıcı yönetici olur.

## Çevrimiçi demolar

| Site | Ne gösterir |
| --- | --- |
| <https://cube.newlifex.com> | Resmi Vue kaplamalı 3. nesil demo |
| <https://sso.newlifex.com> | NewLife kullanıcı merkezi (MVC sürümü, `UserCenter` ile değiştiriliyor) |
| <https://cube3.newlifex.com> | Swagger ve Scalar ile API belgeleri |

## Platform desteği

| Öğe | Kapsam |
| --- | --- |
| Hedef çerçeveler | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| İşletim sistemi ve CPU | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| Veritabanları | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | MVC dışı temel için JIT/AOT çiftleri olarak çalıştırılan 21 duman testi senaryosu |

## Belgeler

- Cube öğreticisi: <https://newlifex.com/cube>
- XCode öğreticisi: <https://newlifex.com/xcode>
- Çekirdek kitaplık öğreticisi: <https://newlifex.com/core>
- Gereksinimler, özellik listesi ve mimari (Çince): [`Doc/`](Doc/)

## Katkıda bulunma

- Ön uç çalışmaları: önce [`Doc/规范/前端.md`](Doc/规范/前端.md) dosyasını okuyun.
- Derleme ve test: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` ve `dotnet test XUnitTest -c Release`.
- Yeni konular: senaryoyu, beklentiyi ve yeniden üretimi açıklayın; performans konularında veri ölçeğini belirtin.
- Yeni kaplamalar: derlemeyi açıklayan bir README ile ayrı bir depoda tutun.
- Göndermeden önce tüm hedef çerçevelerin derlendiğinden emin olun.

## Ekosistem Haritası

NewLife ekosistemi bağımlılıklara göre katmanlanır; her proje bağımsız sürümlenir ve bağımsız olarak yayımlanır. Aşağıdaki harita tüm NewLife depolarında birebir aynıdır; her proje kendi kod deposuna ve ilgili NuGet paketine bağlantı verir.

| Proje | Ne yapar | İndirmeler |
| --- | --- | --- |
| **Temel Altyapı** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife ekosisteminin temel çekirdek kitaplığı: günlük kaydı, yapılandırma, önbellek, ağ, serileştirme, zamanlama ve APM izlemeyi tek çatı altında sunar; yüksek performansı düşük bellek ayırmayla birleştirir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Yüksek performanslı .NET veri ara yazılımı: çok katmanlı önbellek, otomatik tablo ve veritabanı bölümleme ile tür güvenli sorgularla on milyarlarca satırlık tek tabloları destekler, onlarca veritabanıyla uyumludur. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Yüksek performanslı .NET ağ iletişim kitaplığı: TCP/UDP ve SRMP protokollerini destekler; tek makinede 1,77 milyon pps ve 4 milyon uzun ömürlü bağlantı ölçülmüştür. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Birleşik .NET uzak iletişim çerçevesi: SRMP, HTTP ve WebSocket üzerinden RPC, akışlı gönderim, cihaz komutu dağıtımı ve otomatik güncelleme sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Uzun süre çalışan .NET uygulamaları için platformlar arası hizmet çerçevesi: uygulamayı sistem hizmeti olarak kurar; başlatma/durdurma, izleme, yeniden başlatma ve kendi kendini onarmayı tek çatı altında sağlar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife projeleri için dotnet new şablonları: yönetim arka uçları, WebApi, veri katmanı, arka plan görevleri, sistem artalan süreçleri ve ağ hizmetlerini kapsar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Veri Depolama ve Mesajlaşma** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Yüksek performanslı .NET Redis istemcisi: mikrosaniye düzeyinde gecikme, yerleşik bağlantı havuzu ve ileti kuyrukları sunar; Alibaba Cloud, Tencent Cloud ve Huawei Cloud Redis ile uyumludur. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Tamamen yönetilen .NET RocketMQ istemcisi: Remoting ve gRPC olmak üzere iki protokolle bağlanır, üçüncü taraf bağımlılığı yoktur; Apache RocketMQ ve çeşitli bulut ileti kuyruklarıyla uyumludur. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Üçüncü taraf bağımlılığı olmayan MQTT protokolü uygulaması: aynı pakette istemci ve Broker sunar, 3.1'den 5.0'a kadar sürümleri kapsar; yerleşik kümeleme, köprüleme ve kural motoru içerir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Saf C# karma veritabanı: hem gömülü hem ağ üzerinden çalışır; tek motorda ilişkisel, zaman serisi, ileti kuyruğu ve anahtar-değer depolamayı birleştirir, klasörü kopyalayarak yedek alıp taşıyabilirsiniz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Saf C# ile yazılmış, üçüncü taraf bağımlılığı olmayan MySQL ADO.NET sürücüsü: pipeline tabanlı toplu yazma ve uçtan uca zaman uyumsuz işlemlerle verimi artırır; XCode ve EF desteği sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Saf C# TDengine ADO.NET sürücüsü: adrese göre REST, WebSocket veya yerel RPC'yi otomatik seçer; ilk ikisi için makinede yerel dinamik kitaplık gerekmez. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Saf C# ile yazılmış, üçüncü taraf bağımlılığı olmayan ADO.NET sürücüsü: tek paket PrestoDB ve Trino ile uyumludur; XCode ile öncelikli olarak uyumludur, salt okunur EF Core/EF6 desteği sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web ve Dağıtık** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | .NET için hızlı yönetim arka ucu geliştirme altyapısı: bir varlığı tanımladığınız anda kullanıcı izinleri ve standart API'lerle yönetim arka ucunuz hazır olur; SSO, OAuth sunucusu ve çok kiracılı yapı yerleşiktir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Cube için Vue 3 + Element Plus ön yüz teması: arka uçta denetleyici ve alan meta verilerini tanımladığınızda kullanılabilir CRUD sayfaları hemen oluşur; kısmi geçersiz kılmayı ve mikro ön yüz birleştirmeyi destekler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube için React 19 + Ant Design 6 ön yüz teması: arka uçtaki alan meta verilerine göre liste ve formlar üretir; NewLife.Cube ile birlikte paketi eklediğinizde eksiksiz bir yönetim arka ucu elde edersiniz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Dağıtık uygulamaların hizmet kaydı ve keşfi, yapılandırma, izleme, yayınlama ve ağ geçidi işlerini tek platformda toplar; uygulamaya iki satır kod eklemek, düğüme bir ajan kurmak yeterlidir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Saf .NET dağıtık görev zamanlama ve gerçek zamanlı veri hesaplama platformu: büyük görevleri paralel parçalara böler, hataları otomatik yeniden dener; sizin tek yapmanız gereken bir Handler yazmaktır. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **Yapay Zeka, Arayüz ve Görü** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | .NET için açık kaynak AI temel kitaplığı: birleşik IChatClient arabirimiyle 47 model sağlayıcısına bağlanır; işlev çağırma, MCP, çok modlu ve çok ajanlı yetenekler sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | NewLife.AI tabanlı açık kaynak standart web sohbet sistemi ve AI ağ geçidi: çok modelli sohbet, beceri ve kullanım yönetimi sunar; bağımsız olarak dağıtılabilir veya ASP.NET Core içine gömülebilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Tamamen yönetilen .NET görüntü temel kitaplığı: sistem grafik bileşenlerine ihtiyaç duymadan çok biçimli kodlama/kod çözme, piksel işleme ve 2D oluşturma yapar; NativeAOT desteği sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Endüstriyel kontrol HMI uygulamaları, izleme panelleri ve yerli bilişim ofis çözümleri için platformlar arası arayüz çerçevesi: arayüz ağacı, yerleşim, stil ve giriş yönlendirmesini tamamen yönetilen biçimde sunar; yerel köprülemeyi önceler, gerektiğinde kendi çizimine düşer. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | .NET için görüntü anlama kitaplığı: pikselleri aranabilir ve karar vermeye elverişli metin, barkod, nesne ve yüz sonuçlarına dönüştürür; tanıma motoru değiştirilebilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | .NET için tablosal ve akış verileri üzerinde makine öğrenmesi kitaplığı: veri alma, eğitme, kaydetme ve tahmin olmak üzere dört adımda iş tablolarını dağıtılabilir modellere dönüştürür; ONNX ile dışarıda eğitilmiş modelleri yeniden kullanır. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Endüstriyel ve IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Nesnelerin İnterneti standart kitaplığı: birleşik sürücü arabirimlerini, cihaz modellerini ve aktarım sözleşmelerini tanımlar; IoT platformunu donanım sürücülerinden ayırır ve seri port, TCP, HTTP gibi ortak sürücüler sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Endüstriyel saha Modbus protokol kitaplığı: hem master hem slave tarafı hazırdır; 19 işlev kodunu ve TCP/UDP/RTU/ASCII aktarımlarını kapsar, ardışık adresleri birleştirip toplu okumayı destekler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens S7 protokol kitaplığı: S7-200'den S7-1500'e kadar serilere tamamen yönetilen erişim sağlar; DB ve giriş/çıkış alanlarında okuma-yazmayı destekler, yerleşik PLC emülatörü içerir ve standart IoT sürücüsü olarak kullanılabilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron PLC protokol kitaplığı: FINS/TCP, FINS/UDP ve HostLink ile ağ ve seri port modellerini kapsar; üçüncü taraf bağımlılığı olmadan bellek alanı okuma-yazma ve cihaz izleme sağlar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi PLC iletişim kitaplığı: seri FxLinks ile MC ve SLMP Ethernet çerçeveleri üzerinden FX, Q, iQ-R gibi serileri kapsar; tamamen yönetilen biçimde çalışır ve ticari lisanslı kitaplıklara ihtiyaç duymaz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Schneider PLC iletişim sürücüsü: Modbus TCP üzerinden %MW, %M, %I, %QW gibi yerel adresleri çözümler; etiket tabanlı okuma-yazma ve otomatik tür dönüşümüyle protokol ayrıntılarını gizler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA ve OPC DA protokol sürücüsü: iki tür OPC sunucusunu birleşik IoT nokta okuma-yazma arabirimine dönüştürür; kalite kodu ve zaman damgası içeren sonuçlar döndürür; süreç denetimi ve üretim verisi toplamaya yöneliktir. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP bina otomasyonu protokol yığını: cihaz keşfi, özellik okuma-yazma, COV değişiklik aboneliği ve alarm işlemeyi tamamen yönetilen biçimde uygular; hem istemci hem sunucu içerir ve IoT platformu sürücüsü olarak kullanılabilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN ağ ve uygulama sunucusu tam yığını: saf C# ile yazılmıştır; Semtech ağ geçitlerine bağlanır, OTAA/ABP katılımını, Class A/C aşağı yönlü zamanlamasını ve veri kalıcılığını üstlenir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Hafif bir nesnelerin İnterneti platformu ve uç ağ geçidi: güney yönünde, cihaz tarafında NewLife.IoT sürücüleriyle veri toplar; kuzey yönünde, üst katmana HTTP/MQTT üzerinden raporlar ve denetim komutları gönderir; kendi platformunuzu kurarken başlangıç iskeleti olarak kullanılabilir. | — |
| **Araç Telematiği** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 araç konumlandırma ve izleme için uçtan uca çözüm: 2011/2013/2019 sürümlerinin üçünü ve 70'ten fazla ileti gövdesini kapsar; TCP ağ geçidi, web yönetimi ve tüketici hizmetleriyle birlikte gelir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 standartlarına dayalı platformlar arası bağlantı protokolü: üst ve alt düzey ulaştırma denetim platformları için istemci ve sunucu sağlar; bağlantı şifrelemeyi destekler ve 2011/2013/2019 iş iletilerinin üç sürümünü kapsar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 araç içi video protokolü: RTP'yi çözümleyip FLV/fMP4'e yeniden sarar; TCP/UDP bağlantısı, HTTP/WebSocket canlı yayını ve kayıt oynatmayı sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Alan Bileşenleri** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | .NET için açık kaynak ofis belgesi kitaplığı: dış bağımlılık olmadan Excel, Word, PPT, PDF ve benzeri biçimleri tek çatı altında okur ve yazar; AI ile düzenleme için yapı anlık görüntüsü ve çapa tabanlı yamalar sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | .NET için platformlar arası ses işleme kitaplığı: kodlama/kod çözmeyi, DSP'yi, ses ön işlemeyi ve kapsayıcı okuma-yazmayı öncelikle tamamen yönetilen biçimde uygular; sinyal zinciri serbestçe birleştirilebilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | IoT izleme ve gerçek zamanlı akış için .NET video kitaplığı: kodlama/kod çözmeyi, kapsayıcıları ve akış gönderimini çerçeve düzeyinde API'lerle düzenler; ONVIF, GB/T 28181 gibi video senaryolarını kapsar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Tek bir IMap arabirimiyle Baidu, AMap, Tencent ve Tianditu gibi coğrafi hizmetleri birleştirir; yerleşik koordinat dönüşümü ve çoklu anahtar için devre kesici sayesinde sağlayıcı değiştirmek için kod değiştirmeniz gerekmez. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Sunucular için IPv4 coğrafi konum kitaplığı: çevrimdışıyken bellek eşlemeli ikili aramayla tüm tabloyu yüklemekten kaçınır; çevrimiçi mod isteğe bağlıdır ve önbelleklidir, veri dosyası otomatik güncellenir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Personel devam takibi, vardiya planlama ve faturalama için çevrimdışı Çin tatil kitaplığı: yıllara göre tatil ve telafi iş günü düzenlemelerini yerleşik olarak içerir, gelecek yılları hesaplayabilir; ay takvimi ve yirmi dört güneş terimini de sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Araçlar ve Ürünler** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Geliştiriciler ve BT operasyon ekipleri için platformlar arası çevrimdışı araç kutusu: kod üretimi, ağ ve endüstriyel cihaz hata ayıklama, şifreleme ve şifre çözme, düzenli ifadeler ve metin işleme gibi günlük işlevleri bir araya getirir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit test yürütme sırasını denetleme kitaplığı: kaynak kodu sırasına göre çalışmayı destekler; TestOrder özniteliğiyle öncelik de belirleyebilirsiniz, böylece birbirine bağımlı testler beklenen sırada çalışır. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Proxy sunucusu barındırıcısı: tek süreçte NAT bağlantı noktası yönlendirmesini, HTTP ileri ve ters proxy'lerini birlikte barındırır; sistem hizmeti olarak kurulabilir, yapılandırma sıcak yeniden yüklemesini ve NativeAOT desteğini sunar. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Kutudan çıktığı gibi kullanılabilen, kendi barındırılan Git platformu: genel ve özel depolar ile ekip ve kişi düzeyinde iki kademeli izinleri destekler; kod göz atma, Blame incelemesi ve işlem denetimi yerleşiktir. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Eski bir ana bilgisayar uygulamasından başlatılabilen .NET çalışma zamanı yükleyicisi: işletim sistemine göre LTS/STS sürümünü otomatik seçip sessizce kurar; eski Windows ve Linux sürümlerini kapsar. | — |

> Rozetler her projenin birincil NuGet paketini gösterir; OPC için UA ve DA olmak üzere iki paket yan yana sunulur. Diğer tema, uzantı ve uydu paketleri ilgili NuGet sayfalarında listelenir. Tabloda listelenmeyen diğer bileşenler (Office uzantıları, çeşitli protokol sürücüleri, temalar vb.) [NewLifeX kuruluşunda](https://github.com/NewLifeX) ve [newlifex.com](https://newlifex.com) adresinde bulunabilir.

## Ekip

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

NewLife ekibi 2002 yılında kuruldu; yirmi yılı aşkın süredir .NET, nesnelerin İnterneti ve yapay zeka teknoloji ekosistemine odaklanıyor. Yaklaşık yüz açık kaynak projeye öncülük ediyor (ekosistem haritasında 48 ana proje yer alıyor) ve “öğrenmenin kıdemi olmaz — ustalık saygı kazandırır” ilkesini benimsiyor.

Açık kaynak projeleri enerji, lojistik ve kargo, sağlık, otomotiv elektroniği, endüstriyel kontrol, eğitim, sınır ötesi e-ticaret, kurumsal yönetim, internet, büyük veri ve yerli bilgi teknolojisi gibi sektörleri kapsıyor; bu sektörlere yazılım ve donanımı bütünleştiren çözümler sunuyor.

Açık kaynak bileşenleri NuGet'ten toplam <!--nuget-total:start-->6.97M<!--nuget-total:end--> kez indirildi (tüm ekosistem genelinde, 2026-12 itibarıyla).

Web sitesi: https://newlifex.com · Açık kaynak kuruluşu: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat Resmi Hesabı: 智能大石头 (takip etmek için tarayın)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisans

Bu proje [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE) lisansı altında lisanslanmıştır; `newlife.snk` güçlü ad sertifikası, derlemeleri kendiniz derleyip değiştirebilmeniz için yayımlanmıştır ve kaynaklar atıf yapılmadan değiştirilip yeniden dağıtılabilir.

> Bu proje size yardımcı oluyorsa, lütfen Star verin, ekibinizle paylaşın veya Issue/PR yoluyla iyileştirme önerileri sunun.
