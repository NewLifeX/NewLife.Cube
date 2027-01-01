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

زیست‌بوم NewLife بر پایه وابستگی‌ها لایه‌بندی شده است و هر پروژه نسخه و چرخه انتشار مستقل خود را دارد. نقشه زیر در همه مخزن‌های NewLife عیناً یکسان است؛ هر پروژه به مخزن کد و بسته NuGet متناظر خود پیوند دارد.

| پروژه | کارکرد | دانلودها |
| --- | --- | --- |
| **پایه** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | کتابخانه هسته پایه زیست‌بوم NewLife: ثبت لاگ، پیکربندی، حافظه نهان، شبکه، سریال‌سازی، زمان‌بندی و ردیابی APM را یکپارچه ارائه می‌دهد و کارایی بالا را با تخصیص حافظه کم همراه می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | میان‌افزار داده .NET با کارایی بالا: با حافظه نهان چندسطحی، شاردینگ و تفکیک خودکار جدول‌ها و پایگاه‌های داده و پرس‌وجوی نوع‌قوی، جدول‌های منفرد در مقیاس ده‌ها میلیارد ردیف را پشتیبانی می‌کند و با ده‌ها پایگاه داده سازگار است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | کتابخانه ارتباط شبکه .NET با کارایی بالا: از پروتکل‌های TCP/UDP و SRMP پشتیبانی می‌کند و در آزمون روی یک ماشین به 1.77 میلیون pps و 4 میلیون اتصال دیرپا رسیده است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | چارچوب یکپارچه ارتباط از راه دور .NET: فراخوانی RPC، ارسال جریانی، ارسال دستور به دستگاه‌ها و به‌روزرسانی خودکار را روی SRMP، HTTP و WebSocket ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | چارچوب سرویس چندپلتفرمی برای برنامه‌های دیرپای .NET: برنامه را به‌عنوان سرویس سیستم نصب می‌کند و راه‌اندازی، توقف، پایش، راه‌اندازی مجدد و خودترمیمی را یکپارچه فراهم می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | مجموعه قالب‌های dotnet new برای پروژه‌های NewLife: پنل مدیریت، WebApi، لایه داده، کارهای پس‌زمینه، سرویس نگهبان سیستم و سرویس‌های شبکه را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **داده و پیام‌رسانی** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | کلاینت Redis برای .NET با کارایی بالا: تأخیر در حد میکروثانیه، مخزن اتصال و صف پیام داخلی، سازگار با Redis در Alibaba Cloud، Tencent Cloud و Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | کلاینت کاملاً مدیریت‌شده RocketMQ برای .NET: اتصال با دو پروتکل Remoting و gRPC، بدون هیچ وابستگی شخص ثالث، سازگار با Apache RocketMQ و صف‌های پیام چند سرویس ابری. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | پیاده‌سازی پروتکل MQTT بدون هیچ وابستگی شخص ثالث: کلاینت و Broker هر دو در یک بسته، پوشش نسخه‌های 3.1 تا 5.0، همراه با خوشه‌بندی، پل و موتور قواعد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | پایگاه داده هیبریدی تماماً C#: در دو حالت نهفته و شبکه‌ای کار می‌کند و یک موتور، پایگاه داده رابطه‌ای، سری‌زمانی، صف پیام و ذخیره‌سازی کلید-مقدار را یکجا دارد؛ برای پشتیبان‌گیری و انتقال کافی است پوشه را کپی کنید. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | درایور ADO.NET برای MySQL، تماماً C# و بدون وابستگی شخص ثالث: با نوشتن دسته‌ای خط‌لوله‌ای و ناهمگامی در کل مسیر، توان عبوری را بالا می‌برد و از XCode و EF پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | درایور ADO.NET TDengine تماماً C#: بر اساس آدرس، خودکار میان REST، WebSocket یا RPC بومی انتخاب می‌کند؛ دو گزینه نخست به کتابخانه پویا روی ماشین نیاز ندارند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | درایور ADO.NET تماماً C# و بدون وابستگی شخص ثالث: یک بسته برای PrestoDB و Trino، با اولویت سازگاری با XCode و پشتیبانی فقط‌خواندنی از EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **وب و توزیع‌شده** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | زیرساخت توسعه سریع پنل مدیریت برای .NET: با تعریف هر موجودیت، پنل مدیریتی با مجوزهای کاربر و API استاندارد به‌دست می‌آید؛ SSO، سرور OAuth و چندمستأجری به‌صورت داخلی فراهم است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | پوسته فرانت‌اند Cube با Vue 3 + Element Plus: پس از تعریف کنترلر و فراداده فیلدها در بک‌اند، صفحه‌های CRUD آماده به‌دست می‌آید؛ امکان بازنویسی موضعی و سوار کردن روی ریزفرانت‌اند وجود دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | پوسته فرانت‌اند Cube با React 19 + Ant Design 6: بر پایه فراداده فیلدهای بک‌اند فهرست‌ها و فرم‌ها را تولید می‌کند؛ با NewLife.Cube و افزودن بسته‌ها، پنل مدیریت کامل فراهم می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | ثبت و کشف سرویس، پیکربندی، پایش، انتشار و دروازه برنامه‌های توزیع‌شده را در یک پلتفرم گرد می‌آورد؛ برای اتصال، برنامه دو خط کد اضافه می‌کند و هر گره یک عامل نصب می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | پلتفرم زمان‌بندی کارهای توزیع‌شده و محاسبه داده بلادرنگ تماماً .NET: کارهای بزرگ را به بخش‌های موازی تقسیم می‌کند و در صورت خطا خودکار تلاش مجدد می‌کند؛ کسب‌وکار فقط یک Handler می‌نویسد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **هوش مصنوعی، رابط کاربری و بینایی** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | کتابخانه پایه هوش مصنوعی متن‌باز برای .NET: با رابط یکپارچه IChatClient به 47 ارائه‌دهنده سرویس مدل وصل می‌شود و فراخوانی تابع، MCP، چندوجهی و چندعاملی را فراهم می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | سیستم گفتگوی وب استاندارد و دروازه هوش مصنوعی متن‌باز بر پایه NewLife.AI: گفتگو با چند مدل، مدیریت مهارت‌ها و مصرف را فراهم می‌کند و می‌توان آن را مستقل مستقر کرد یا در ASP.NET Core جاسازی کرد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | کتابخانه پایه تصویرپردازی .NET با کد کاملاً مدیریت‌شده: بدون نیاز به مؤلفه‌های گرافیکی سیستم، کدگذاری و رمزگشایی چندقالبی، پردازش پیکسل و رندر دوبعدی را انجام می‌دهد و از NativeAOT پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | چارچوب رابط کاربری چندپلتفرمی برای HMI صنعتی، پنل‌های پایش و محیط‌های اداری بومی‌سازی‌شده: درخت رابط کاربری، چیدمان، سبک و مسیریابی ورودی را کاملاً مدیریت‌شده فراهم می‌کند؛ پل بومی در اولویت است و رسم سفارشی نقش پشتیبان را دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | کتابخانه درک بینایی برای .NET: پیکسل‌ها را به نتایج متن، بارکد، شیء و چهره تبدیل می‌کند که قابل جستجو و تصمیم‌گیری هستند؛ موتور تشخیص قابل جایگزینی است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | کتابخانه یادگیری ماشین برای داده‌های جدولی و جریانی در .NET: با چهار گام دریافت داده، آموزش، ذخیره و پیش‌بینی، جدول‌های کسب‌وکار را به مدل‌های قابل استقرار تبدیل می‌کند و با ONNX از خروجی آموزش بیرونی بهره می‌گیرد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **صنعتی و IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | کتابخانه استاندارد اینترنت اشیا: رابط یکپارچه درایور، مدل شیء و قرارداد انتقال را تعریف می‌کند تا پلتفرم IoT از درایورهای سخت‌افزاری جدا شود؛ درایورهای عمومی پورت سریال، TCP و HTTP را نیز ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | کتابخانه پروتکل Modbus برای محیط صنعتی: هر دو سمت اصلی و پیرو را دارد، 19 کد عملکرد و انتقال‌های TCP/UDP/RTU/ASCII را پوشش می‌دهد و جمع‌آوری دسته‌ای با ادغام آدرس‌های پیوسته را پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | کتابخانه پروتکل S7 زیمنس: دسترسی کاملاً مدیریت‌شده به خانواده‌های S7-200 تا S7-1500، خواندن و نوشتن نواحی DB و ورودی/خروجی، شبیه‌ساز PLC داخلی و قابلیت استفاده به‌عنوان درایور استاندارد IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | کتابخانه پروتکل PLC Omron: با FINS/TCP، FINS/UDP و HostLink مدل‌های شبکه‌ای و سریالی را پوشش می‌دهد و بدون وابستگی شخص ثالث، خواندن و نوشتن نواحی حافظه و پایش دستگاه را ممکن می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | کتابخانه ارتباط PLC میتسوبیشی: با FxLinks سریالی و قاب‌های اترنت MC و SLMP خانواده‌های FX، Q و iQ-R را پوشش می‌دهد؛ کاملاً مدیریت‌شده است و به کتابخانه‌های دارای مجوز تجاری وابسته نیست. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | درایور ارتباط PLC اشنایدر: بر پایه Modbus TCP آدرس‌های بومی مانند %MW، %M، %I و %QW را تجزیه می‌کند و با خواندن و نوشتن برچسبی و تبدیل نوع خودکار، جزئیات پروتکل را پنهان می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | درایور پروتکل OPC UA و OPC DA: دو نوع سرور OPC را زیر یک رابط خواندن و نوشتن نقاط IoT یکپارچه می‌کند و نتیجه را با کد کیفیت و برچسب زمانی برمی‌گرداند؛ برای کنترل فرایند و جمع‌آوری داده تولیدی. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | پشته پروتکل اتوماسیون ساختمان BACnet/IP: کشف دستگاه، خواندن و نوشتن ویژگی‌ها، اشتراک تغییر COV و مدیریت هشدار را کاملاً مدیریت‌شده پیاده‌سازی می‌کند؛ هم کلاینت و هم سرور دارد و می‌تواند درایور پلتفرم IoT باشد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | پشته کامل سرور شبکه و برنامه LoRaWAN: پیاده‌سازی تماماً C#، اتصال به گیت‌وی‌های Semtech، ثبت شبکه OTAA/ABP، زمان‌بندی ارسال پایین‌رو Class A/C و ذخیره‌سازی داده‌ها. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | پلتفرم سبک اینترنت اشیا و دروازه لبه: در سمت جنوبی با درایورهای NewLife.IoT داده دستگاه‌ها را جمع می‌کند و در سمت شمالی با HTTP/MQTT گزارش می‌دهد و فرمان می‌فرستد؛ می‌تواند اسکلت پلتفرم سفارشی باشد. | — |
| **تله‌ماتیک خودرو** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | زنجیره کامل موقعیت‌یابی و پایش خودرو JT/T 808: پوشش سه نسخه 2011/2013/2019 و بیش از 70 بدنه پیام، همراه با دروازه TCP، مدیریت وب و سرویس مصرف. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | پروتکل اتصال پلتفرم‌های نظارتی JT/T 809: کلاینت و سرور پلتفرم‌های حمل‌ونقل سطح بالا و پایین را فراهم می‌کند، رمزگذاری پیوند را پشتیبانی می‌کند و پیام‌های سه نسخه 2011/2013/2019 را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | پروتکل ویدیوی درون‌خودرو JT/T 1078: RTP را تجزیه و به FLV/fMP4 بازبسته‌بندی می‌کند؛ اتصال TCP/UDP، پخش زنده HTTP/WebSocket و پخش دوباره ضبط‌ها را ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مؤلفه‌های دامنه** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | کتابخانه متن‌باز اسناد اداری برای .NET: خواندن و نوشتن یکپارچه قالب‌های Excel، Word، PPT و PDF بدون هیچ وابستگی بیرونی، همراه با عکس فوری ساختاری و وصله‌های لنگر برای ویرایش با هوش مصنوعی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | کتابخانه پردازش صدا چندپلتفرمی برای .NET: کدگذاری و رمزگشایی، DSP، پیش‌پردازش گفتار و خواندن و نوشتن ظرف‌ها را با اولویت کد مدیریت‌شده پیاده می‌کند؛ زنجیره سیگنال آزادانه ترکیب می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | کتابخانه ویدیویی .NET برای پایش اینترنت اشیا و پخش جریانی بلادرنگ: با API در سطح فریم، کدگذاری و رمزگشایی، ظرف‌ها و پخش جریانی را سازمان می‌دهد و سناریوهای ONVIF و GB/T 28181 را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | با یک رابط IMap سرویس‌های جغرافیایی Baidu، AMap، Tencent و Tianditu را یکپارچه می‌کند؛ تبدیل مختصات و قطع‌کن مدار برای چند کلید داخلی است و تغییر ارائه‌دهنده در کسب‌وکار نیازی به تغییر کد ندارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | کتابخانه مکان‌یابی IPv4 برای سمت سرور: در حالت آفلاین با جستجوی دودویی روی نگاشت حافظه از بارگذاری کل جدول پرهیز می‌کند، در حالت آنلاین اختیاری است و حافظه نهان دارد و فایل داده خودکار به‌روزرسانی می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | کتابخانه آفلاین تعطیلات چین برای حضور و غیاب، برنامه‌ریزی شیفت و محاسبه هزینه: تعطیلات و جابه‌جایی روزهای کاری سال‌های گذشته را در خود دارد، سال‌های آینده را محاسبه می‌کند و تقویم قمری و 24 دوره خورشیدی را همراه دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **ابزارها و محصولات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | جعبه‌ابزار آفلاین چندپلتفرمی برای توسعه‌دهندگان و مدیران سیستم: تولید کد، اشکال‌زدایی شبکه و دستگاه‌های صنعتی، رمزگذاری و رمزگشایی، عبارت باقاعده و پردازش متن را یکجا دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | کتابخانه کنترل ترتیب اجرای آزمون xUnit: اجرا به ترتیب کد منبع را پشتیبانی می‌کند و با ویژگی TestOrder می‌توان اولویت تعیین کرد تا آزمون‌های وابسته به ترتیب همان‌گونه که انتظار می‌رود اجرا شوند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | میزبان سرور پروکسی: در یک فرایند هم‌زمان NAT پرت‌فورواردینگ و پروکسی HTTP مستقیم و معکوس را میزبانی می‌کند، می‌تواند سرویس سیستم شود و به‌روزرسانی گرم پیکربندی و NativeAOT را پشتیبانی می‌کند. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | پلتفرم Git خودمیزبان آماده به کار: مخزن‌های عمومی و خصوصی و مجوزهای دو سطحی تیم و فرد را پشتیبانی می‌کند و مرور کد، بازبینی Blame و ممیزی عملیات را در خود دارد. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | نصب‌کننده زمان اجرای .NET که می‌تواند از میزبان‌های نسخه قدیمی آغاز شود: بر اساس سیستم نسخه LTS/STS را خودکار انتخاب و بی‌صدا نصب می‌کند و Windows و Linux قدیمی را پوشش می‌دهد. | — |

> نشان‌ها بسته اصلی NuGet هر پروژه را نشان می‌دهند؛ برای OPC هر دو بسته UA و DA در کنار هم آمده است. سایر بسته‌های موضوعی، بسته‌های افزونه و ماهواره‌ای در صفحه NuGet مربوط به هر پروژه فهرست شده‌اند. دیگر مؤلفه‌هایی که در جدول نیامده‌اند (افزونه‌های Office، درایورهای پروتکل، پوسته‌ها و غیره) در [سازمان NewLifeX](https://github.com/NewLifeX) و [newlifex.com](https://newlifex.com) در دسترس هستند.

## تیم

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تیم NewLife در سال 2002 بنیان‌گذاری شد و بیش از دو دهه را در زیست‌بوم فناوری .NET، اینترنت اشیا و هوش مصنوعی گذرانده است؛ نزدیک به 100 پروژه متن‌باز را رهبری می‌کند (نقشه زیست‌بوم 48 پروژه اصلی را در بر دارد) و شعار آن این است: «دانش ارشدیت نمی‌شناسد — تسلط، احترام می‌آورد».

پروژه‌های متن‌باز این تیم صنایع برق، لجستیک و پست، بهداشت و درمان، الکترونیک خودرو، کنترل صنعتی، آموزش، تجارت الکترونیک فرامرزی، مدیریت سازمانی، اینترنت، داده‌های کلان و فناوری اطلاعات بومی چین را پوشش می‌دهند و برای این صنایع راه‌حل‌های یکپارچه نرم‌افزاری و سخت‌افزاری ارائه می‌دهند.

مؤلفه‌های متن‌باز تا 2026-12 در مجموع <!--nuget-total:start-->6.97M<!--nuget-total:end--> بار از NuGet دانلود شده‌اند (به‌حساب کل زیست‌بوم).

وب‌سایت: https://newlifex.com · سازمان متن‌باز: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>حساب رسمی WeChat: 智能大石头 (برای دنبال‌کردن اسکن کنید)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## مجوز

این پروژه تحت مجوز [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE) منتشر شده است؛ گواهی strong-name به نام `newlife.snk` منتشر شده تا بتوانید خودتان اسمبلی‌ها را بسازید و جایگزین کنید، و کدهای منبع را می‌توان بدون ذکر منبع تغییر داد و بازتوزیع کرد.

> اگر این پروژه برای شما مفید است، خوشحال می‌شویم آن را Star کنید، با تیمتان به اشتراک بگذارید یا پیشنهادهای بهبود را از طریق Issue/PR ارسال کنید.
