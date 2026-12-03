# NewLife.Cube (魔方) - حوّل جدول قاعدة بيانات إلى نظام إدارة جاهز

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

**NewLife.Cube هو إطار ويب .NET يحوّل جدول قاعدة بيانات إلى نظام إدارة جاهز للاستخدام.** تعطيه فئة كيان (أو جدولاً)، فيمنحك تسجيل الدخول والمستخدمين والأدوار والقوائم والصلاحيات على مستوى الإجراءات وصفحات القائمة والتفاصيل والإضافة والتعديل والحذف والبحث والتصدير والرسوم وسجل التدقيق وتعدد المستأجرين وواجهة Web API قياسية. لا تكتب أي كود للواجهة الأمامية.

ثلاثة أمور تميّزه:

- **حقل يُعرّف مرة واحدة، وكل الصفحات تتبعه.** ينشر الخادم بيانات الحقول الوصفية على `/meta`، وتبني كل واجهة القوائم والنماذج والبحث والتفاصيل منها. أضف عموداً فيتحدث الواجهة تلقائياً.
- **خادم واحد، واجهات أمامية متعددة.** الجيل الثالث يعتمد API أولاً ويفصل الواجهة عن الخادم. يعمل الخادم نفسه مع واجهة Vue الرسمية و10 واجهات مستقلة (React وAngular وSvelte وغيرها). تغيير الواجهة يعني تغيير مرجع حزمة واحد.
- **مُثبت في الإنتاج.** الكود نفسه يشغّل العرض العام <https://cube.newlifex.com> ومركز مستخدمي NewLife <https://sso.newlifex.com>. تعاملت طبقة البيانات مع جدول واحد من 10 مليارات صف.

**المحتويات**: [ما يمكنه فعله](#ما-يمكنه-فعله) · [لقطات الشاشة](#لقطات-الشاشة) · [كيفية الاستخدام](#كيفية-الاستخدام) · [جيلان](#جيلان) · [مصفوفة الواجهات](#مصفوفة-الواجهات) · [مركز المستخدمين](#مركز-مستخدمي-newlife) · [التوثيق](#التوثيق)

## ما يمكنه فعله

| ما تحتاجه | ما يقدمه Cube |
| --- | --- |
| لوحة إدارة لجدولك | `EntityController<T>`: القائمة والتفاصيل والإضافة والتعديل والحذف والحذف الجماعي والبحث والتصدير والرسوم وسجل التغييرات من فئة تحكم واحدة |
| المستخدمون والأدوار والصلاحيات | نموذج مدمج للمستخدم/الدور/القائمة/الإجراء. أول مستخدم يصبح مسؤولاً |
| مركز مستخدمين أو SSO | خادم OAuth 2.0، وSSO كعميل/خادم، وJWT، وتسجيل دخول خارجي، وMFA، وتحقق بالبريد/الرسائل |
| SaaS متعدد المستأجرين | مفتاح واحد لعزل المستأجرين وقوائمهم وحقولهم والتبديل أثناء التشغيل |
| API لعملاء آخرين | CRUD بنمط REST، وبيانات `/meta`، وتوثيق Swagger/Scalar، ومغلّف `ApiResponse` القياسي |
| أحجام كبيرة | XCode ORM مع تقسيم تلقائي وفصل القراءة/الكتابة وذاكرة من المستوى الثاني؛ مُثبت بجدول من 10 مليارات صف |
| الذكاء الاصطناعي | مساعد مدمج: محادثة، وتعبئة نماذج، وتحليل بيانات، وبث SSE |
| أي واجهة أمامية | واجهة Vue الرسمية و10 واجهات مستقلة، جميعها تعمل بالبيانات الوصفية نفسها |

## لقطات الشاشة

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="Workbench"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="تسجيل الدخول"></a><br><sub>تسجيل الدخول · رمز التحقق / OAuth / تعدد المستأجرين</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="القائمة"></a><br><sub>القائمة · البحث / الأعمدة / عرض الرسم البياني</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="النموذج"></a><br><sub>النموذج · عناصر تعتمد على البيانات الوصفية</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="مركز الحساب"></a><br><sub>مركز الحساب · الملف الشخصي والأمان</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="مساعد AI"></a><br><sub>مساعد AI · محادثة متدفقة وملء النماذج</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="السمة الداكنة"></a><br><sub>السمة الداكنة</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="الجوال"></a><br><sub>تصميم الجوال</sub></td>
  </tr>
</table>

## كيفية الاستخدام

### شغّل مركز المستخدمين الجاهز أولاً

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

افتح العنوان الظاهر في الطرفية وسجّل الدخول بـ `admin/admin`. أول مستخدم يصبح مسؤولاً. ستحصل على مركز مستخدمين عامل: المستخدمون والأدوار والقوائم والصلاحيات وOAuth/SSO وسجل التدقيق، مع مثال مدرسي صغير ومعرض لعناصر التحكم.

### أنشئ مشروعك

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### أضف جدولاً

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

هذا كل عمل الواجهة الأمامية. يولّد Cube القائمة والنموذج والبحث والتفاصيل وAPI من بيانات الكيان الوصفية.

## جيلان

| | الجيل الثاني (MVC) | الجيل الثالث (API، موصى به) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| العرض | Razor على الخادم | SPA منفصلة عن الواجهة |
| الواجهات | ACE (افتراضي) وLayui؛ 7 سمات مجمدة | Vue الرسمية + 10 واجهات مستقلة |
| الأنسب لـ | مشاريع MVC القائمة والصفحات المعروضة على الخادم | المشاريع الجديدة والواجهات المتعددة والجوال والتطبيقات المصغرة |
| مركز المستخدمين | `CubeSSO` | `UserCenter` |

## مصفوفة الواجهات

### الجيل الثاني (MVC): ACE وLayui هما الخياران الشائعان

| الواجهة | التقنية | الموقع | الحالة |
| --- | --- | --- | --- |
| **ACE** (default) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | Maintained |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | Maintained |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | This repository, separate NuGet packages | Frozen: compiles only, no new features |

### الجيل الثالث (API): Vue الرسمية + 10 واجهات مستقلة

| الواجهة | التقنية | المستودع |
| --- | --- | --- |
| **Vue** (official) | Vue 3 + Element Plus | `NewLife.Cube.Vue` in this repository |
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

> تستهلك جميع واجهات الجيل الثالث بيانات الخادم الوصفية نفسها وحزمة npm المشتركة `@newlifex/cube`. أضف مرجع حزمة (أو مشروع) الواجهة وسيكتشفها Cube تلقائياً؛ اختر الواجهة النشطة بإعداد `SpaSkin`. حزم `NewLife.Cube.Vue` و`NewLife.Cube.React` و`NewLife.Cube.ArcoVue` و`NewLife.Cube.Soybean` منشورة على NuGet، والبقية تُبنى من مستودعاتها.

## مركز مستخدمي NewLife

`UserCenter/` مركز مستخدمين قابل للنشر مبني على الجيل الثالث. يركز على الهوية والمنصة: المستخدمون والأدوار والقوائم والصلاحيات وOAuth/SSO وتعدد المستأجرين وتدقيق الأمان، مع مثال مدرسي صغير ومعرض لعناصر التحكم.

يحتوي كل مستودع واجهة من الجيل الثالث على مشروع `UserCenter` نفسه موصولاً بواجهته. لتغيير مظهر مركز المستخدمين، انشر `UserCenter` من ذلك المستودع؛ تبقى قاعدة البيانات والصلاحيات والبيانات كما هي. بهذه الطريقة يمكن لمركز مستخدمين واحد تدوير 10 واجهات دون ترحيل بيانات.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

تسجيل الدخول الافتراضي: `admin/admin`؛ أول مستخدم يصبح مسؤولاً.

## عروض مباشرة

| الموقع | المحتوى |
| --- | --- |
| <https://cube.newlifex.com> | عرض الجيل الثالث بواجهة Vue الرسمية |
| <https://sso.newlifex.com> | مركز مستخدمي NewLife (إصدار MVC، يتم استبداله بـ `UserCenter`) |
| <https://cube3.newlifex.com> | توثيق API مع Swagger وScalar |

## دعم المنصات

| العنصر | التغطية |
| --- | --- |
| أطر العمل الهدف | net6.0 وnet7.0 وnet8.0 وnet9.0 وnet10.0 وnet11.0 |
| نظام التشغيل والمعالج | Windows وLinux وmacOS؛ x64 وx86 وarm64 وarm وloongarch64 وriscv64 وs390x |
| قواعد البيانات | MySql وSQLite وSqlServer وOracle وPostgreSql وSqlCe وAccess وDM |
| NativeAOT | 21 سيناريو دخاني للأساس غير MVC، بأزواج JIT/AOT |

## التوثيق

- دليل Cube: <https://newlifex.com/cube>
- دليل XCode: <https://newlifex.com/xcode>
- دليل مكتبة Core: <https://newlifex.com/core>
- المتطلبات وقائمة الميزات والهندسة (بالصينية): [`Doc/`](Doc/)

## المساهمة

- اقرأ [`Doc/规范/前端.md`](Doc/规范/前端.md) قبل العمل على الواجهة الأمامية.
- البناء والاختبار: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` و`dotnet test XUnitTest -c Release`.
- في البلاغات اذكر السيناريو والمتوقع وخطوات الإعادة؛ وأرفق حجم البيانات لموضوعات الأداء.
- الواجهات الجديدة تُوضع في مستودع منفصل مع README يشرح البناء.
- تأكد من ترجمة جميع TFM قبل الإرسال.

## خريطة المنظومة

NewLife منظومة متعدّدة الطبقات من مشاريع مفتوحة المصدر تُصدَر بإصدارات مستقلة. الخريطة أدناه مشتركة حرفيًا بين جميع مستودعات NewLife؛ وكل مشروع يرتبط بمستودعه وبحزمته الرئيسية على NuGet.

| المشروع | الوظيفة | التنزيلات |
| --- | --- | --- |
| **الأساس** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | التسجيل والتهيئة والتخزين المؤقت والشبكات والتسلسل والجدولة وتتبّع أداء APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | وسيط بيانات: جداول واحدة بمستوى عشرات المليارات من الصفوف، تقسيم تلقائي للجداول، فصل القراءة عن الكتابة، وأكثر من 10 قواعد بيانات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | مكتبة شبكات عالية الأداء: 1.77 مليون pps / 14.5 Gbps على جهاز واحد (TCP 1KB، 2026-10)، و4 ملايين اتصال TCP طويل الأمد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | إطار اتصال بروتوكولي وRPC لتطبيقات العميل/الخادم وأجهزة إنترنت الأشياء. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | يثبّت تطبيقات .NET كخدمات حارسة لنظام التشغيل: خدمات Windows وsystemd في Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | قوالب مشاريع `dotnet new` للطرفية وweb وAPI والخدمات والبيانات وإنترنت الأشياء. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **البيانات والمراسلة** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | عميل Redis بزمن استجابة بالميكروثانية، وملايين العمليات في الثانية، وقوائم رسائل مدمجة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | عميل RocketMQ مُدار بالكامل لـ Apache RocketMQ وخدمة رسائل Alibaba Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | عميل وخادم MQTT، بما في ذلك الاتصال بـ Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | قاعدة بيانات هجينة بلغة C#: مدمجة أو شبكية، وعلائقية، وسلاسل زمنية، وقائمة رسائل، وKV في واحد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | برنامج تشغيل MySql وطبقة مساعدة مبنية على مكدّس بيانات NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | برنامج تشغيل TDengine ADO.NET مُدار بالكامل، يدعم نقل REST وWebSocket وRPC الأصلي دون أي اعتماديات أصلية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | برنامج تشغيل Presto/Trino ADO.NET مكتوب بلغة C# خالصة، بلا اعتماديات خارجية ومع تكامل XCode ORM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web والأنظمة الموزّعة** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | إطار منصة إدارة سريعة: الصلاحيات، والدخول الموحّد SSO، وخادم OAuth، وتوليد واجهات CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | نموذج واجهة أمامية منفصلة لـ Cube: خلفية WebAPI مع Swagger وعملاء React وVue وBlazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | منصة خدمات موزّعة: إدارة العقد، وAPM، ومركز الإعدادات، ومركز التسجيل، ومركز النشر. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | منصة موزّعة للمهام وجدولة البيانات الفورية، مع التقسيم وإعادة المحاولة وإعادة التعبئة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **الذكاء الاصطناعي والرؤية** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | عميل موحّد لـ 46 مزوّد LLM بالإضافة إلى ChatAI، تطبيق ويب جاهز للمحادثة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | أساس معالجة صور مُدار بالكامل: نموذج البكسل وعقود الترميز والرسم والبيانات الوصفية دون اعتماديات أصلية. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | خوارزميات الرؤية: OCR والباركود وكشف الأجسام والتعرّف على الوجوه فوق NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | تعلّم آلي جدولي لـ .NET: حوّل جداول قواعد البيانات وأوراق Excel إلى نماذج تنبؤ وتصنيف جاهزة للنشر. | — |
| **الصناعة وإنترنت الأشياء** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | مكتبة معايير إنترنت الأشياء التي تعرّف عقود البروتوكولات وتجريدات الأجهزة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | تنفيذ Modbus TCP/RTU/ASCII فوق NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | بروتوكول Siemens PLC فوق NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | بروتوكول Omron PLC فوق NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | بروتوكول Mitsubishi Melsec PLC فوق NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | برنامج تشغيل اتصال PLC من شنايدر مبني على Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | عميل OPC للوصول إلى البيانات الصناعية. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | مكدّس بروتوكول BACnet لأتمتة المباني. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | بروتوكول LoRaWAN منخفض الطاقة للغاية لاتصالات إنترنت الأشياء بعيدة المدى. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | منصة إنترنت أشياء مفتوحة المصدر وخفيفة، مع إدارة البوابات والأجهزة. | — |
| **تليماتيكا المركبات** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | بروتوكول تحديد مواقع المركبات JT/T 808: أكثر من 70 جسم رسالة، 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | بروتوكول JT/T 809 بين المنصات لجهات إدارة النقل. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | فيديو داخل المركبة JT/T 1078: تحليل RTP وإعادة التجميع إلى FLV/fMP4 والبث المباشر. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مكوّنات المجال** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | حزمة واحدة لـ Excel وWord وPPT وPDF وأكثر من 15 صيغة مستندات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | صوت عبر المنصات: مرمّزات، وإدخال/إخراج الأجهزة، وDSP، وحاويات، وبث. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | مرمّزات الفيديو وصيغ الحاويات ومعالجة الإطارات والبث. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | واجهة موحّدة فوق Baidu وAMap وTencent وTianditu مع الترميز الجغرافي وتحويل الإحداثيات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | تحديد الموقع الجغرافي لعناوين IPv4 بقاعدة بيانات غير متصلة مُعيّنة في الذاكرة، وواجهة API عبر الإنترنت كبديل. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | مكتبة للتعرف على الأعياد الصينية وأيام العمل المعدّلة، مع بيانات سنوية مدمجة ودعم للأعياد القمرية، وتعمل دون اتصال بالكامل. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **الأدوات والمنتجات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | صندوق أدوات المطوّر: الشبكات والمنفذ التسلسلي والتشفير والتعبيرات النمطية وModbus وMQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | امتدادات لاختبارات الوحدة: فئات أساسية واختبارات معتمدة على البيانات ومساعدة في حقن التبعيات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | نظام استضافة ذاتية لإدارة الشيفرة المصدرية Git. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | يثبّت بيئة تشغيل .NET المطابقة تلقائيًا عند التشغيل من مضيف أقدم. | — |

> تعرض الشارات الحزمة الرئيسية لكل مشروع؛ أما حزم السمات والإضافات والحزم التابعة فمذكورة في صفحاتها على NuGet. الحزم التي تتجاوز 30 حزمة وغير المذكورة هنا (FTP وإضافات Office وبرامج تشغيل البروتوكولات وغيرها) متاحة في [منظمة NewLifeX](https://github.com/NewLifeX) وعلى [newlifex.com](https://newlifex.com).

## الفريق

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تأسّست NewLife في عام 2002، وأمضت أكثر من عقدين في منظومة .NET وإنترنت الأشياء، وتدير ما يقارب 100 مشروع مفتوح المصدر (44 منها مشاريع رئيسية)، وتقدّم حلولًا متكاملة للبرمجيات والأجهزة لقطاعات الكهرباء والخدمات اللوجستية والرعاية الصحية والتحكّم الصناعي والإنترنت. ونلتزم بمبدأ "لا أسبقية في التعلّم — الإتقان يكسب الاحترام".

نُزّلت المكوّنات مفتوحة المصدر <!--nuget-total:start-->6.48M<!--nuget-total:end--> مرة من NuGet (على مستوى المنظومة بأكملها، حتى 2026-10).

الموقع: https://newlifex.com · المنظمة مفتوحة المصدر: https://github.com/NewLifeX

<details>
<summary>حساب WeChat الرسمي: 智能大石头 (امسح للاشتراك)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## الترخيص

MIT License © 2002-2026 فريق NewLife

[GitHub](https://github.com/NewLifeX/NewLife.Cube) | [Website](https://newlifex.com)
