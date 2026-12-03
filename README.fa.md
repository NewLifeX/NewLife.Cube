# NewLife.Cube (魔方) - یک جدول پایگاه داده را به یک سیستم مدیریت آماده تبدیل کنید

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ ممکن است این ترجمه از نسخه اصلی عقب‌تر باشد؛ نسخه معتبر [English README](README.md) است.

**NewLife.Cube یک چارچوب وب .NET است که یک جدول پایگاه داده را به یک سیستم مدیریت آماده تبدیل می‌کند.** یک کلاس موجودیت (یا یک جدول) به آن بدهید؛ در عوض ورود، کاربران، نقش‌ها، منوها، مجوزهای سطح عملیات، صفحه‌های فهرست/جزئیات/افزودن/ویرایش/حذف، جستجو، خروجی، نمودارها، گزارش‌های حسابرسی، چندمستأجری و یک Web API استاندارد می‌گیرید. هیچ کد فرانت‌اندی نمی‌نویسید.

سه چیز این چارچوب را متمایز می‌کند:

- **یک تعریف فیلد، همه صفحه‌ها از آن پیروی می‌کنند.** بک‌اند فراداده فیلدها را در `/meta` منتشر می‌کند؛ هر پوسته فهرست، فرم، جستجو و صفحه جزئیات را از روی آن می‌سازد. یک ستون به موجودیت اضافه کنید و رابط کاربری خودبه‌خود به‌روز می‌شود.
- **یک بک‌اند، فرانت‌اندهای متعدد.** نسل 3 با رویکرد API-first ساخته شده و فرانت‌اند از بک‌اند جدا است. همان بک‌اند با پوسته رسمی Vue و 10 پوسته مستقل (React، Angular، Svelte و بیشتر) کار می‌کند. با تغییر یک ارجاع بسته، ظاهر عوض می‌شود.
- **در محیط عملیاتی اثبات‌شده.** همین کد دموی عمومی <https://cube.newlifex.com> و مرکز کاربری NewLife <https://sso.newlifex.com> را اجرا می‌کند. لایه داده یک جدول واحد با 10 میلیارد ردیف را مدیریت کرده است.

**محتوا**: [چه کارهایی می‌کند](#چه-کارهایی-میکند) · [تصاویر](#تصاویر) · [نحوه استفاده](#نحوه-استفاده) · [دو نسل](#دو-نسل) · [ماتریس پوسته‌ها](#ماتریس-پوستهها) · [مرکز کاربری](#مرکز-کاربری-newlife) · [مستندات](#مستندات)

## چه کارهایی می‌کند

| نیاز شما | Cube چه می‌دهد |
| --- | --- |
| یک بک‌اند مدیریتی برای جدول‌های شما | `EntityController<T>`: فهرست، جزئیات، افزودن، ویرایش، حذف، حذف دسته‌ای، جستجو، خروجی، نمودارها و گزارش تغییرات، از یک کلاس کنترلر |
| کاربران، نقش‌ها و مجوزها | مدل داخلی مجوز کاربر/نقش/منو/عملیات. اولین کاربر مدیر می‌شود |
| مرکز کاربری یا SSO | سرور OAuth 2.0، کلاینت/سرور SSO، JWT، ورود از سرویس‌های خارجی، MFA و تأیید ایمیل/پیامک |
| SaaS چندمستأجری | یک سوئیچ برای جداسازی مستأجر، منوهای مستأجر، فیلدهای مستأجر و تغییر مستأجر در زمان اجرا |
| API برای کلاینت‌های دیگر | CRUD به سبک RESTful، فراداده فیلدهای `/meta`، مستندات Swagger/Scalar و قالب پاسخ استاندارد `ApiResponse` |
| داده‌های بزرگ | ORM XCode با شاردینگ خودکار، تفکیک خواندن/نوشتن و حافظه نهان سطح دوم؛ اثبات‌شده با یک جدول 10 میلیارد ردیفی |
| هوش مصنوعی | دستیار داخلی: گفتگو، پرکردن فرم، تحلیل داده و پخش SSE |
| چندزبانه | بومی‌سازی زمان اجرای بک‌اند (32 زبان) به‌همراه واژه‌نامه مشترک 11 زبانه فرانت‌اند (`@newlifex/cube/i18n`)؛ نام سامانه، منوها و فیلدهای `/meta` از زبان درخواست پیروی می‌کنند |
| هر فرانت‌اند | پوسته رسمی Vue به‌همراه 10 پوسته مستقل، همه با همان فراداده هدایت می‌شوند |

## تصاویر

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="میز کار"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="ورود"></a><br><sub>ورود · کپچا / OAuth / مستأجر</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="فهرست"></a><br><sub>فهرست · جستجو / ستون‌ها / نمای نمودار</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="فرم"></a><br><sub>فرم · کنترل‌های فراداده‌محور</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="مرکز حساب"></a><br><sub>مرکز حساب · نمایه و امنیت</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="دستیار هوش مصنوعی"></a><br><sub>دستیار هوش مصنوعی · گفتگوی جریانی و پرکردن فرم</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="پوسته تاریک"></a><br><sub>پوسته تاریک</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="موبایل"></a><br><sub>چیدمان موبایل</sub></td>
  </tr>
</table>

## نحوه استفاده

### ابتدا مرکز کاربری آماده را اجرا کنید

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

نشانی چاپ‌شده در کنسول را باز کنید و با `admin/admin` وارد شوید. اولین کاربر مدیر می‌شود. یک مرکز کاربری آماده با کاربران، نقش‌ها، منوها، مجوزها، OAuth/SSO و گزارش‌های حسابرسی دریافت می‌کنید. این پروژه هیچ موجودیت، جدول یا کنترلر نمایشی اضافه نمی‌کند؛ اجرای تازه فقط منوهای داخلی **System** و **Cube management** را نشان می‌دهد.

### پروژه خودتان را بسازید

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### یک جدول اضافه کنید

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

همین تمام کار فرانت‌اند است. Cube فهرست، فرم، جستجو، جزئیات و API را از فراداده موجودیت می‌سازد.

## دو نسل

| | نسل 2 (MVC) | نسل 3 (API، پیشنهادی) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| رندر | Razor سمت سرور | SPA با فرانت‌اند جدا |
| پوسته‌ها | ACE (پیش‌فرض) و Layui؛ 7 پوسته منجمد | Vue رسمی + 10 پوسته مستقل |
| مناسب برای | پروژه‌های MVC موجود و صفحه‌های رندرشده در سرور | پروژه‌های جدید، چند فرانت‌اند، موبایل و مینی‌برنامه‌ها |
| مرکز کاربری | `CubeSSO` | `UserCenter` |

## ماتریس پوسته‌ها

### نسل 2 (MVC): ACE و Layui گزینه‌های رایج هستند

| پوسته | پشته | مکان | وضعیت |
| --- | --- | --- | --- |
| **ACE** (پیش‌فرض) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | نگهداری می‌شود |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | نگهداری می‌شود |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | همین مخزن، بسته‌های NuGet جداگانه | منجمد: فقط کامپایل می‌شود، ویژگی جدیدی ندارد |

### نسل 3 (API): Vue رسمی + 10 پوسته مستقل

| پوسته | پشته | مخزن |
| --- | --- | --- |
| **Vue** (رسمی) | Vue 3 + Element Plus | `NewLife.Cube.Vue` در همین مخزن |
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

> همه پوسته‌های نسل 3 از همان فراداده بک‌اند و بسته npm مشترک `@newlifex/cube` استفاده می‌کنند. یک بسته پوسته (یا پروژه) را ارجاع دهید و Cube آن را کشف می‌کند؛ پوسته فعال را با تنظیم `SpaSkin` انتخاب کنید. `NewLife.Cube.Vue`، `NewLife.Cube.React`، `NewLife.Cube.ArcoVue` و `NewLife.Cube.Soybean` از قبل روی NuGet هستند؛ پوسته‌های دیگر از مخزن‌های خودشان ساخته می‌شوند.

## مرکز کاربری NewLife

`UserCenter/` یک مرکز کاربری قابل استقرار ساخته‌شده روی نسل 3 است. عمداً یک میزبان نازک است: بدون موجودیت، جدول، کنترلر نمایشی یا مدل آزمایشی سفارشی — فقط راه‌اندازی، احراز هویت و منوهای داخلی **System** و **Cube management**. داده‌های کسب‌وکار از جدول‌های موجود Cube/SSO می‌آید، بنابراین یک اجرای تازه بدون مهاجرت داده کاربران، نقش‌ها، منوها، مجوزها، OAuth/SSO، چندمستأجری و حسابرسی امنیتی را در اختیار شما می‌گذارد.

هر مخزن پوسته نسل 3 همان پروژه `UserCenter` را همراه دارد که به آن پوسته وصل شده است. برای تغییر ظاهر مرکز کاربری خود، `UserCenter` آن مخزن را منتشر کنید؛ پایگاه داده، مجوزها و داده‌ها ثابت می‌مانند. این‌گونه یک مرکز کاربری می‌تواند 10 پوسته را بدون مهاجرت داده جابه‌جا کند.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

ورود پیش‌فرض: `admin/admin`؛ اولین کاربر مدیر می‌شود.

## دموهای آنلاین

| سایت | چه چیزی نشان می‌دهد |
| --- | --- |
| <https://cube.newlifex.com> | دموی نسل 3 با پوسته رسمی Vue |
| <https://sso.newlifex.com> | مرکز کاربری NewLife (نسخه MVC، در حال جایگزینی با `UserCenter`) |
| <https://cube3.newlifex.com> | مستندات API با Swagger و Scalar |

## پشتیبانی پلتفرم

| مورد | پوشش |
| --- | --- |
| چارچوب‌های هدف | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| سیستم‌عامل و CPU | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| پایگاه‌های داده | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | 21 سناریوی دود برای شالوده غیر-MVC، اجراشده به‌صورت جفت‌های JIT/AOT |

## مستندات

- آموزش Cube: <https://newlifex.com/cube>
- آموزش XCode: <https://newlifex.com/xcode>
- آموزش کتابخانه هسته: <https://newlifex.com/core>
- الزامات، فهرست ویژگی‌ها و معماری (چینی): [`Doc/`](Doc/)

## مشارکت

- کار فرانت‌اند: ابتدا [`Doc/规范/前端.md`](Doc/规范/前端.md) را بخوانید.
- ساخت و آزمون: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` و `dotnet test XUnitTest -c Release`.
- مسائل جدید: سناریو، انتظار و بازتولید را توضیح دهید؛ برای موضوع‌های کارایی، مقیاس داده را هم ذکر کنید.
- پوسته‌های جدید: آن‌ها را در مخزنی جداگانه با یک README که مراحل ساخت را توضیح می‌دهد نگه دارید.
- پیش از ارسال، مطمئن شوید همه چارچوب‌های هدف کامپایل می‌شوند.

## نقشه زیست‌بوم

NewLife یک زیست‌بوم لایه‌ای از پروژه‌های متن‌باز با نسخه‌بندی مستقل است. نقشه زیر عیناً در همه مخزن‌های NewLife استفاده می‌شود؛ هر پروژه به مخزن خود و بسته اصلی NuGet خود پیوند دارد.

| پروژه | کارکرد | دانلودها |
| --- | --- | --- |
| **پایه** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | ثبت لاگ، پیکربندی، حافظه نهان، شبکه، سریال‌سازی، زمان‌بندی و ردیابی APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | میان‌افزار داده: جدول‌های منفرد در مقیاس ده‌ها میلیارد ردیف، شاردینگ خودکار، تفکیک خواندن/نوشتن، بیش از 10 پایگاه داده. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | کتابخانه شبکه پرکارایی: 1.77M pps / 14.5 Gbps روی یک ماشین (TCP 1KB، 2026-10)، 4M اتصال TCP دیرپا. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | چارچوب ارتباط پروتکلی و RPC برای برنامه‌های کلاینت/سرور و دستگاه‌های IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | برنامه‌های .NET را به‌عنوان دیمن سیستم‌عامل نصب می‌کند: سرویس‌های Windows و systemd لینوکس. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | قالب‌های پروژه `dotnet new` برای پروژه‌های کنسول، وب، API، سرویس، داده و IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **داده و پیام‌رسانی** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | کلاینت Redis با تأخیر میکروثانیه‌ای، میلیون‌ها عملیات در ثانیه و صف‌های پیام داخلی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | کلاینت RocketMQ کاملاً مدیریت‌شده برای Apache RocketMQ و Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | کلاینت و سرور MQTT، شامل اتصال به Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | پایگاه داده هیبریدی به C#: نهفته یا شبکه‌ای، رابطه‌ای، سری زمانی، صف پیام و KV در یک بسته. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | درایور MySql و لایه کمکی ساخته‌شده روی پشته داده NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | درایور ADO.NET کاملاً مدیریت‌شده TDengine با انتقال‌های REST، WebSocket و RPC بومی، بدون وابستگی بومی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | درایور ADO.NET کاملاً C# برای Presto/Trino بدون هیچ وابستگی شخص ثالث و با یکپارچگی ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **وب و توزیع‌شده** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | چارچوب سریع پلتفرم مدیریت: مجوزها، SSO، سرور OAuth و اسکلت‌بندی CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | نمونه فرانت‌اند جداشده برای Cube: بک‌اند WebAPI با Swagger به‌همراه کلاینت‌های React، Vue و Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | پلتفرم سرویس توزیع‌شده: مدیریت گره، APM، مرکز پیکربندی، رجیستری و مرکز انتشار. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | پلتفرم زمان‌بندی کارهای توزیع‌شده و داده بلادرنگ با شاردینگ، تلاش مجدد و پرکردن عقب‌افتاده. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **هوش مصنوعی و بینایی** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | کلاینت یکپارچه برای 46 ارائه‌دهنده LLM به‌همراه ChatAI، یک برنامه گفتگوی وب آماده اجرا. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | شالوده تصویرپردازی کاملاً مدیریت‌شده: مدل پیکسل، قراردادهای کدک، رسم و فراداده بدون هیچ وابستگی بومی. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | الگوریتم‌های بینایی: OCR، بارکد، تشخیص شیء و تشخیص چهره بر پایه NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | یادگیری ماشین جدولی برای .NET: جدول‌های پایگاه داده و برگه‌های Excel را به مدل‌های پیش‌بینی و طبقه‌بندی قابل استقرار تبدیل می‌کند. | — |
| **صنعتی و IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | کتابخانه استاندارد IoT که قراردادهای پروتکل و انتزاع‌های دستگاه را تعریف می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | پیاده‌سازی Modbus TCP/RTU/ASCII بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | پروتکل PLC زیمنس بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | پروتکل PLC Omron بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | پروتکل PLC Mitsubishi Melsec بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | درایور ارتباط PLC Schneider ساخته‌شده روی Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | کلاینت OPC برای دسترسی به داده صنعتی. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | پشته پروتکل اتوماسیون ساختمان BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | پروتکل گسترده‌باند کم‌مصرف LoRaWAN برای اتصال IoT در فواصل دور. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | پلتفرم IoT متن‌باز سبک با مدیریت گیت‌وی و دستگاه. | — |
| **تله‌ماتیک خودرو** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | پروتکل موقعیت‌یابی خودرو JT/T 808: بیش از 70 بدنه پیام، 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | پروتکل پلتفرم به پلتفرم JT/T 809 برای سازمان‌های حمل‌ونقل. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | ویدیوی درون‌خودرو JT/T 1078: تجزیه RTP، بازبسته‌بندی FLV/fMP4 و پخش زنده. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مؤلفه‌های دامنه** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | یک بسته برای Excel، Word، PPT، PDF و بیش از 15 قالب سند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | صدای چندپلتفرمی: کدک‌ها، ورودی/خروجی دستگاه، DSP، ظرف‌ها و پخش جریانی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | کدک‌های ویدیو، قالب‌های ظرف، پردازش فریم و پخش جریانی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | رابط یکپارچه روی Baidu، AMap، Tencent و Tianditu با ژئوکدینگ و تبدیل مختصات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | مکانیابی جغرافیایی IPv4 با پایگاه داده نگاشت‌شده در حافظه به‌صورت آفلاین و API آنلاین به‌عنوان جایگزین. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | کتابخانه تشخیص تعطیلات چین و روزهای کاری جابه‌جاشده با داده سالانه داخلی و پشتیبانی از جشن‌های قمری، کاملاً آفلاین. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **ابزارها و محصولات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | جعبه ابزار توسعه‌دهنده: شبکه، پورت سریال، رمزنگاری، عبارت باقاعده، Modbus و MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | افزونه‌های آزمون واحد: کلاس‌های پایه آزمون، آزمون‌های داده‌گرا و کمک‌تابع‌های تزریق وابستگی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | سیستم مدیریت کد منبع Git خودمیزبان. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | هنگام اجرا از یک میزبان قدیمی، زمان اجرای .NET متناسب را به‌طور خودکار نصب می‌کند. | — |

> نشان‌ها بسته اصلی هر پروژه را نشان می‌دهند؛ بسته‌های پوسته، افزونه و ماهواره‌ای در صفحه‌های NuGet هر پروژه فهرست شده‌اند. بیش از 30 بسته که در اینجا فهرست نشده‌اند (FTP، افزونه‌های Office، درایورهای پروتکل و بیشتر) در [سازمان NewLifeX](https://github.com/NewLifeX) و در [newlifex.com](https://newlifex.com) در دسترس هستند.

## تیم

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تیم NewLife در سال 2002 بنیان‌گذاری شد و بیش از دو دهه را در زیست‌بوم .NET و IoT گذرانده است؛ نزدیک به 100 پروژه متن‌باز (که 44 از آن‌ها هسته این نقشه هستند) را نگهداری می‌کند و راه‌حل‌های یکپارچه نرم‌افزاری و سخت‌افزاری برای صنایع برق، لجستیک، بهداشت و درمان، کنترل صنعتی و اینترنت ارائه می‌دهد. شعار ما این است: «دانش ارشدیت نمی‌شناسد — تسلط، احترام می‌آورد».

مؤلفه‌های متن‌باز <!--nuget-total:start-->6.48M<!--nuget-total:end--> بار از NuGet دانلود شده‌اند (در کل زیست‌بوم، تا 2026-10).

وب‌سایت: https://newlifex.com · سازمان متن‌باز: https://github.com/NewLifeX

<details>
<summary>حساب رسمی WeChat: 智能大石头 (برای دنبال‌کردن اسکن کنید)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## مجوز

این پروژه تحت مجوز [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE) منتشر شده است؛ گواهی strong-name به نام `newlife.snk` منتشر شده تا بتوانید خودتان اسمبلی‌ها را بسازید و جایگزین کنید، و کدهای منبع را می‌توان بدون ذکر منبع تغییر داد و بازتوزیع کرد.

> اگر این پروژه برای شما مفید است، خوشحال می‌شویم آن را Star کنید، با تیمتان به اشتراک بگذارید یا پیشنهادهای بهبود را از طریق Issue/PR ارسال کنید.
