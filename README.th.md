# NewLife.Cube (魔方) - เปลี่ยนตารางฐานข้อมูลให้เป็นระบบหลังบ้านที่ใช้งานได้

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ คำแปลนี้อาจล้าสมัย ฉบับที่ถือเป็นทางการคือ [README ภาษาอังกฤษ](README.md)

**NewLife.Cube คือเฟรมเวิร์กเว็บ .NET ที่เปลี่ยนตารางฐานข้อมูลหนึ่งตารางให้เป็นระบบหลังบ้านที่ใช้งานได้จริง** เพียงให้คลาสเอนทิตีหนึ่งคลาส (หรือชี้ไปที่ตาราง) คุณจะได้ระบบเข้าสู่ระบบ ผู้ใช้ บทบาท เมนู สิทธิ์ระดับแอ็กชัน หน้าแสดงรายการ/รายละเอียด/เพิ่ม/แก้ไข/ลบ การค้นหา การส่งออก แผนภูมิ บันทึกการตรวจสอบ (audit log) การรองรับหลายผู้เช่า (multi-tenant) และ Web API มาตรฐาน โดยไม่ต้องเขียนโค้ดฟรอนต์เอนด์แม้แต่บรรทัดเดียว

สามสิ่งที่ทำให้แตกต่าง:

- **นิยามฟิลด์ครั้งเดียว ทุกหน้าตามให้เอง** แบ็กเอนด์เผยแพร่เมทาดาทาของฟิลด์ที่ `/meta`; สกินทุกตัวเรนเดอร์รายการ ฟอร์ม การค้นหา และหน้ารายละเอียดจากเมทาดาทานั้น เพิ่มคอลัมน์ในเอนทิตี แล้ว UI จะอัปเดตตามเอง
- **แบ็กเอนด์เดียว ฟรอนต์เอนด์ได้หลายแบบ** เจเนอเรชัน 3 เป็นแบบ API-first และแยกฟรอนต์เอนด์ออกจากกัน แบ็กเอนด์ชุดเดียวกันใช้ได้กับสกิน Vue อย่างเป็นทางการและสกินอิสระอีก 10 ตัว (React, Angular, Svelte และอื่น ๆ) เปลี่ยนแพ็กเกจอ้างอิงตัวเดียวก็เปลี่ยนหน้าตาได้
- **ผ่านการใช้งานจริงในโปรดักชัน** โค้ดชุดเดียวกันขับเคลื่อนเดโมสาธารณะ <https://cube.newlifex.com> และศูนย์ผู้ใช้ NewLife <https://sso.newlifex.com> ชั้นข้อมูลเคยรองรับตารางเดียวที่มีขนาด 1 หมื่นล้านแถว

**สารบัญ**: [ทำอะไรได้บ้าง](#ทำอะไรได้บ้าง) · [ภาพหน้าจอ](#ภาพหน้าจอ) · [วิธีใช้งาน](#วิธีใช้งาน) · [สองเจเนอเรชัน](#สองเจเนอเรชัน) · [เมทริกซ์สกิน](#เมทริกซ์สกิน) · [ศูนย์ผู้ใช้](#ศูนย์ผู้ใช้-newlife) · [เอกสาร](#เอกสาร)

## ทำอะไรได้บ้าง

| คุณต้องการ | Cube ให้คุณ |
| --- | --- |
| ระบบหลังบ้านสำหรับตารางของคุณ | `EntityController<T>`: รายการ รายละเอียด เพิ่ม แก้ไข ลบ ลบแบบกลุ่ม การค้นหา การส่งออก แผนภูมิ และบันทึกการเปลี่ยนแปลง จากคลาสคอนโทรลเลอร์คลาสเดียว |
| ผู้ใช้ บทบาท และสิทธิ์ | โมเดลสิทธิ์ผู้ใช้/บทบาท/เมนู/แอ็กชันในตัว ผู้ใช้คนแรกจะกลายเป็นผู้ดูแลระบบ |
| ศูนย์ผู้ใช้หรือ SSO | เซิร์ฟเวอร์ OAuth 2.0, ไคลเอนต์/เซิร์ฟเวอร์ SSO, JWT, การเข้าสู่ระบบภายนอก, MFA และการยืนยันทางอีเมล/SMS |
| SaaS หลายผู้เช่า | สวิตช์เดียวสำหรับการแยกผู้เช่า เมนูแยกผู้เช่า ฟิลด์แยกผู้เช่า และสลับผู้เช่าขณะรัน |
| API สำหรับไคลเอนต์อื่น | RESTful CRUD, เมทาดาทาฟิลด์ `/meta`, เอกสาร Swagger/Scalar และซอง `ApiResponse` มาตรฐาน |
| ข้อมูลขนาดใหญ่ | XCode ORM พร้อมการแบ่งชาร์ดอัตโนมัติ การแยกอ่าน/เขียน และแคชระดับที่สอง พิสูจน์แล้วกับตารางเดียว 1 หมื่นล้านแถว |
| AI | ผู้ช่วยในตัว: แชท กรอกฟอร์ม วิเคราะห์ข้อมูลเชิงลึก และสตรีมมิ่ง SSE |
| หลายภาษา | การแปลภาษาขณะรันฝั่งแบ็กเอนด์ (32 ภาษา) พร้อมพจนานุกรมฟรอนต์เอนด์ 11 ภาษาที่ใช้ร่วมกัน (`@newlifex/cube/i18n`); ชื่อระบบ เมนู และฟิลด์ `/meta` จะเปลี่ยนตามภาษาของคำขอ |
| ฟรอนต์เอนด์ใดก็ได้ | สกิน Vue อย่างเป็นทางการพร้อมสกินอิสระอีก 10 ตัว ทั้งหมดขับเคลื่อนด้วยเมทาดาทาเดียวกัน |

## ภาพหน้าจอ

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="เวิร์กเบนช์"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="เข้าสู่ระบบ"></a><br><sub>เข้าสู่ระบบ · แคปชา / OAuth / ผู้เช่า</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="รายการ"></a><br><sub>รายการ · ค้นหา / คอลัมน์ / มุมมองแผนภูมิ</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="ฟอร์ม"></a><br><sub>ฟอร์ม · คอนโทรลที่ขับเคลื่อนด้วยเมทาดาทา</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="ศูนย์บัญชี"></a><br><sub>ศูนย์บัญชี · โปรไฟล์และความปลอดภัย</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="ผู้ช่วย AI"></a><br><sub>ผู้ช่วย AI · แชทแบบสตรีมมิ่งและกรอกฟอร์ม</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="ธีมมืด"></a><br><sub>ธีมมืด</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="มือถือ"></a><br><sub>เลย์เอาต์มือถือ</sub></td>
  </tr>
</table>

## วิธีใช้งาน

### เริ่มจากศูนย์ผู้ใช้ที่พร้อมใช้งานก่อน

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

เปิด URL ที่แสดงในคอนโซลแล้วเข้าสู่ระบบด้วย `admin/admin` ผู้ใช้คนแรกจะกลายเป็นผู้ดูแลระบบ คุณจะได้ศูนย์ผู้ใช้ที่ใช้งานได้พร้อมผู้ใช้ บทบาท เมนู สิทธิ์ OAuth/SSO และบันทึกการตรวจสอบ โปรเจ็กต์นี้ไม่มีการเพิ่มเอนทิตี ตาราง หรือคอนโทรลเลอร์ตัวอย่าง; การรันครั้งแรกจะแสดงเฉพาะเมนู **System** และ **Cube management** ที่มีมาในตัว

### สร้างโปรเจ็กต์ของคุณเอง

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### เพิ่มตาราง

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

เท่านี้คืองานฝั่งฟรอนต์เอนด์ทั้งหมด Cube สร้างรายการ ฟอร์ม การค้นหา หน้ารายละเอียด และ API จากเมทาดาทาของเอนทิตีให้เอง

## สองเจเนอเรชัน

| | เจเนอเรชัน 2 (MVC) | เจเนอเรชัน 3 (API, แนะนำ) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| การเรนเดอร์ | Razor ฝั่งเซิร์ฟเวอร์ | SPA ที่แยกฟรอนต์เอนด์ |
| สกิน | ACE (ค่าเริ่มต้น) และ Layui; ธีมหยุดพัฒนา 7 ธีม | Vue อย่างเป็นทางการ + สกินอิสระ 10 ตัว |
| เหมาะกับ | โปรเจ็กต์ MVC เดิมและหน้าที่เรนเดอร์ฝั่งเซิร์ฟเวอร์ | โปรเจ็กต์ใหม่ หลายฟรอนต์เอนด์ มือถือ และมินิโปรแกรม |
| ศูนย์ผู้ใช้ | `CubeSSO` | `UserCenter` |

## เมทริกซ์สกิน

### เจเนอเรชัน 2 (MVC): ACE และ Layui คือตัวเลือกที่ใช้กันทั่วไป

| สกิน | สแตก | ที่ตั้ง | สถานะ |
| --- | --- | --- | --- |
| **ACE** (ค่าเริ่มต้น) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | ดูแลต่อเนื่อง |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | ดูแลต่อเนื่อง |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | คลังนี้ แพ็กเกจ NuGet แยก | หยุดพัฒนา: คอมไพล์ได้เท่านั้น ไม่มีฟีเจอร์ใหม่ |

### เจเนอเรชัน 3 (API): Vue อย่างเป็นทางการ + สกินอิสระ 10 ตัว

| สกิน | สแตก | คลัง |
| --- | --- | --- |
| **Vue** (อย่างเป็นทางการ) | Vue 3 + Element Plus | `NewLife.Cube.Vue` ในคลังนี้ |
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

> สกินเจเนอเรชัน 3 ทั้งหมดใช้เมทาดาทาแบ็กเอนด์ชุดเดียวกันและแพ็กเกจ npm ที่ใช้ร่วมกัน `@newlifex/cube` เพียงอ้างอิงแพ็กเกจ (หรือโปรเจ็กต์) ของสกิน แล้ว Cube จะค้นพบเอง; เลือกสกินที่ใช้งานด้วยการตั้งค่า `SpaSkin` `NewLife.Cube.Vue`, `NewLife.Cube.React`, `NewLife.Cube.ArcoVue` และ `NewLife.Cube.Soybean` มีอยู่บน NuGet แล้ว; สกินอื่น ๆ บิลด์จากคลังของตนเอง

## ศูนย์ผู้ใช้ NewLife

`UserCenter/` คือศูนย์ผู้ใช้ที่นำไปติดตั้งใช้งานได้ สร้างบนเจเนอเรชัน 3 โดยตั้งใจให้เป็นโฮสต์แบบบาง: ไม่มีเอนทิตี ตาราง คอนโทรลเลอร์ตัวอย่าง หรือโมเดลทดสอบที่กำหนดเอง มีเพียงการเริ่มระบบ การยืนยันตัวตน และเมนู **System** กับ **Cube management** ที่มีมาในตัว ข้อมูลธุรกิจมาจากตาราง Cube/SSO ที่มีอยู่แล้ว ดังนั้นการรันครั้งแรกจึงให้ผู้ใช้ บทบาท เมนู สิทธิ์ OAuth/SSO การรองรับหลายผู้เช่า และการตรวจสอบความปลอดภัยได้ทันทีโดยไม่ต้องย้ายข้อมูล

ทุกคลังของสกินเจเนอเรชัน 3 มาพร้อมโปรเจ็กต์ `UserCenter` เดียวกันที่ต่อกับสกินนั้น หากต้องการเปลี่ยนหน้าตาศูนย์ผู้ใช้ของคุณ ให้เผยแพร่ `UserCenter` จากคลังนั้น; ฐานข้อมูล สิทธิ์ และข้อมูลยังคงเดิม นี่คือวิธีที่ศูนย์ผู้ใช้เดียวสลับสกินได้ 10 แบบโดยไม่ต้องย้ายข้อมูล

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

เข้าสู่ระบบเริ่มต้น: `admin/admin`; ผู้ใช้คนแรกจะกลายเป็นผู้ดูแลระบบ

## เดโมออนไลน์

| เว็บไซต์ | สิ่งที่แสดง |
| --- | --- |
| <https://cube.newlifex.com> | เดโมเจเนอเรชัน 3 พร้อมสกิน Vue อย่างเป็นทางการ |
| <https://sso.newlifex.com> | ศูนย์ผู้ใช้ NewLife (ฉบับ MVC กำลังถูกแทนที่ด้วย `UserCenter`) |
| <https://cube3.newlifex.com> | เอกสาร API พร้อม Swagger และ Scalar |

## การรองรับแพลตฟอร์ม

| รายการ | ความครอบคลุม |
| --- | --- |
| เฟรมเวิร์กเป้าหมาย | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| ระบบปฏิบัติการและ CPU | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| ฐานข้อมูล | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | 21 สถานการณ์ smoke สำหรับพื้นฐานที่ไม่ใช่ MVC รันเป็นคู่ JIT/AOT |

## เอกสาร

- บทแนะนำ Cube: <https://newlifex.com/cube>
- บทแนะนำ XCode: <https://newlifex.com/xcode>
- บทแนะนำไลบรารีหลัก: <https://newlifex.com/core>
- ข้อกำหนด รายการฟีเจอร์ และสถาปัตยกรรม (ภาษาจีน): [`Doc/`](Doc/)

## การมีส่วนร่วม

- งานฟรอนต์เอนด์: อ่าน [`Doc/规范/前端.md`](Doc/规范/前端.md) ก่อน
- บิลด์และทดสอบ: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` และ `dotnet test XUnitTest -c Release`
- Issue ใหม่: อธิบายสถานการณ์ ความคาดหวัง และวิธีทำซ้ำ; ระบุขนาดข้อมูลสำหรับหัวข้อด้านประสิทธิภาพ
- สกินใหม่: เก็บไว้ในคลังแยก พร้อม README ที่อธิบายวิธีบิลด์
- ก่อนส่ง ตรวจสอบให้เฟรมเวิร์กเป้าหมายทั้งหมดคอมไพล์ผ่าน

## แผนผังระบบนิเวศ

NewLife คือระบบนิเวศแบบหลายชั้นของโปรเจ็กต์โอเพนซอร์สที่แยกเวอร์ชันจากกัน แผนผังด้านล่างใช้ร่วมกันแบบคำต่อคำในทุกคลังของ NewLife; แต่ละโปรเจ็กต์ลิงก์ไปยังคลังของตนและแพ็กเกจ NuGet หลัก

| โปรเจ็กต์ | หน้าที่ | ดาวน์โหลด |
| --- | --- | --- |
| **รากฐาน** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | การบันทึก, การกำหนดค่า, แคช, เครือข่าย, การทำให้เป็นอนุกรม, การจัดตารางเวลา และ APM tracing | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | มิดเดิลแวร์ข้อมูล: ตารางเดี่ยวระดับหมื่นล้านแถว, sharding อัตโนมัติ, การแยกอ่าน/เขียน, ฐานข้อมูลกว่า 10 ตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | ไลบรารีเครือข่ายประสิทธิภาพสูง: 1.77M pps / 14.5 Gbps บนเครื่องเดียว (TCP 1KB, 2026-10), การเชื่อมต่อ TCP อายุยาว 4M รายการ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | การสื่อสารโปรโตคอลและกรอบ RPC สำหรับแอปพลิเคชันไคลเอนต์/เซิร์ฟเวอร์และอุปกรณ์ IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | ติดตั้งแอปพลิเคชัน .NET เป็นดีมอนของระบบปฏิบัติการ: บริการ Windows และ systemd บน Linux | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | เทมเพลตโปรเจ็กต์ `dotnet new` สำหรับโปรเจ็กต์คอนโซล, เว็บ, API, บริการ, ข้อมูล และ IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **ข้อมูลและข้อความ** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | ไคลเอนต์ Redis ที่มีความหน่วงระดับไมโครวินาที ล้านครั้งต่อวินาที และคิวข้อความในตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | ไคลเอนต์ RocketMQ แบบ managed ล้วน สำหรับ Apache RocketMQ และ Alibaba Cloud Message Queue | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | ไคลเอนต์และเซิร์ฟเวอร์ MQTT รวมถึงการเชื่อมต่อ Alibaba Cloud IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | ฐานข้อมูลไฮบริดใน C#: แบบฝังตัวหรือแบบเครือข่าย, รีเลชันแนล, อนุกรมเวลา, คิวข้อความ และ KV ในตัวเดียว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | ไดรเวอร์ MySql และเลเยอร์ตัวช่วยที่สร้างบนสแตกข้อมูลของ NewLife | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | ไดรเวอร์ TDengine ADO.NET แบบ managed ล้วน พร้อมการขนส่ง REST, WebSocket และ RPC แบบเนทีฟ ไม่ต้องพึ่งไบนารีเนทีฟ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | ไดรเวอร์ Presto/Trino ADO.NET แบบ C# ล้วน ไม่มีดีเพนเดนซีจากบุคคลที่สาม และผสานกับ ORM ของ XCode | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **เว็บและระบบกระจาย** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | กรอบแพลตฟอร์มผู้ดูแลระบบที่รวดเร็ว: สิทธิ์, SSO, เซิร์ฟเวอร์ OAuth และโครง CRUD | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | ตัวอย่างฟรอนต์เอนด์แบบแยกส่วนสำหรับ Cube: แบ็กเอนด์ WebAPI พร้อม Swagger และไคลเอนต์ React, Vue และ Blazor | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | แพลตฟอร์มบริการแบบกระจาย: การจัดการโหนด, APM, ศูนย์การกำหนดค่า, registry และศูนย์ Release | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | แพลตฟอร์มจัดงานแบบกระจายและการจัดตารางข้อมูลแบบเรียลไทม์ พร้อม sharding, retry และ backfill | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI และ Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | ไคลเอนต์แบบรวมศูนย์สำหรับผู้ให้บริการ LLM 46 ราย พร้อม ChatAI แอปแชทเว็บที่พร้อมใช้งาน | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | รากฐาน imaging แบบ managed ล้วน: โมเดลพิกเซล, สัญญา codec, การวาด และเมทาดาทา โดยไม่พึ่งไบนารีเนทีฟ | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | อัลกอริทึม Vision: OCR, บาร์โค้ด, การตรวจจับวัตถุ และการจดจำใบหน้า บนพื้นฐาน NewLife.Imaging | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | แมชชีนเลิร์นนิงแบบตารางสำหรับ .NET: เปลี่ยนตารางฐานข้อมูลและชีต Excel เป็นโมเดลพยากรณ์และจำแนกที่นำไปใช้ได้จริง | — |
| **อุตสาหกรรมและ IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | ไลบรารีมาตรฐาน IoT ที่กำหนดสัญญาโปรโตคอลและนามธรรมของอุปกรณ์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | การใช้งาน Modbus TCP/RTU/ASCII บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | โปรโตคอล PLC ของ Siemens บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | โปรโตคอล PLC ของ Omron บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | โปรโตคอล PLC Mitsubishi Melsec บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | ไดรเวอร์สื่อสาร PLC ของ Schneider ที่สร้างบน Modbus TCP | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | ไคลเอนต์ OPC สำหรับการเข้าถึงข้อมูลอุตสาหกรรม | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | สแตกโปรโตคอล BACnet สำหรับระบบอัตโนมัติในอาคาร | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | โปรโตคอล LoRaWAN กำลังส่งต่ำแบบเครือข่ายกว้าง สำหรับการเชื่อมต่อ IoT ระยะไกล | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | แพลตฟอร์ม IoT โอเพนซอร์สแบบเบา พร้อมการจัดการเกตเวย์และอุปกรณ์ | — |
| **โทรมาติกส์ยานพาหนะ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | โปรโตคอลระบุตำแหน่งยานพาหนะ JT/T 808: ข้อความกว่า 70 ชนิด, 2011/2013/2019 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | โปรโตคอลแพลตฟอร์มถึงแพลตฟอร์ม JT/T 809 สำหรับหน่วยงานขนส่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | วิดีโอในรถ JT/T 1078: การแยกวิเคราะห์ RTP, remux เป็น FLV/fMP4 และการสตรีมสด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **คอมโพเนนต์เฉพาะทาง** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | แพ็กเกจเดียวสำหรับ Excel, Word, PPT, PDF และรูปแบบเอกสารกว่า 15 แบบ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | เสียงข้ามแพลตฟอร์ม: codec, I/O อุปกรณ์, DSP, คอนเทนเนอร์ และสตรีมมิ่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | codec วิดีโอ, รูปแบบคอนเทนเนอร์, การประมวลผลเฟรม และสตรีมมิ่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | อินเทอร์เฟซแบบรวมศูนย์เหนือ Baidu, AMap, Tencent และ Tianditu พร้อม geocoding และการแปลงพิกัด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | การระบุตำแหน่ง IPv4 ด้วยฐานข้อมูลออฟไลน์แบบ memory-mapped และ API ออนไลน์เป็นตัวสำรอง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | ไลบรารีระบุวันหยุดจีนและวันทำการชดเชย พร้อมข้อมูลรายปีในตัวและรองรับเทศกาลจันทรคติ ทำงานแบบออฟไลน์ทั้งหมด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **เครื่องมือและผลิตภัณฑ์** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | กล่องเครื่องมือนักพัฒนา: เครือข่าย, พอร์ตอนุกรม, การเข้ารหัส, regex, Modbus และ MQTT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | ส่วนขยายการทดสอบหน่วย: คลาสฐานสำหรับทดสอบ, การทดสอบแบบขับด้วยข้อมูล และตัวช่วย dependency injection | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | ระบบจัดการซอร์สโค้ด Git ที่โฮสต์เอง | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | ติดตั้งรันไทม์ .NET ที่ตรงกันโดยอัตโนมัติเมื่อเปิดจากโฮสต์รุ่นเก่า | — |

> ป้ายแสดงแพ็กเกจหลักของแต่ละโปรเจ็กต์; แพ็กเกจธีม ส่วนขยาย และแพ็กเกจดาวเทียมแสดงอยู่ในหน้า NuGet ของแต่ละโปรเจ็กต์ แพ็กเกจกว่า 30 รายการที่ไม่ได้ระบุไว้ที่นี่ (FTP, ส่วนขยาย Office, ไดรเวอร์โปรโตคอล และอื่น ๆ) มีอยู่ใน[องค์กร NewLifeX](https://github.com/NewLifeX) และบน [newlifex.com](https://newlifex.com)

## ทีมงาน

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

ทีม NewLife ก่อตั้งในปี 2002 และใช้เวลากว่าสองทศวรรษในระบบนิเวศ .NET และ IoT ดูแลโปรเจ็กต์โอเพนซอร์สเกือบ 100 โปรเจ็กต์ (44 โปรเจ็กต์เป็นแกนของแผนผังนี้) และส่งมอบโซลูชันซอฟต์แวร์และฮาร์ดแวร์แบบครบวงจรสำหรับอุตสาหกรรมพลังงาน โลจิสติกส์ การแพทย์ การควบคุมอุตสาหกรรม และอินเทอร์เน็ต เรายึดคติว่า "การเรียนรู้ไม่มีอาวุโส ผู้เชี่ยวชาญคือผู้ที่ได้รับความนับถือ"

คอมโพเนนต์โอเพนซอร์สถูกดาวน์โหลด <!--nuget-total:start-->6.48M<!--nuget-total:end--> ครั้งจาก NuGet (ทั้งระบบนิเวศ ณ 2026-10)

เว็บไซต์: https://newlifex.com · องค์กรโอเพนซอร์ส: https://github.com/NewLifeX

<details>
<summary>บัญชีทางการ WeChat: 智能大石头 (สแกนเพื่อติดตาม)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## สัญญาอนุญาต

โปรเจ็กต์นี้อยู่ภายใต้สัญญาอนุญาต [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); ใบรับรอง strong-name `newlife.snk` ถูกเผยแพร่เพื่อให้คุณบิลด์และแทนที่แอสเซมบลีได้เอง และซอร์สโค้ดสามารถแก้ไขและแจกจ่ายต่อได้โดยไม่ต้องระบุที่มา

> หากโปรเจ็กต์นี้มีประโยชน์กับคุณ ยินดีต้อนรับให้กด Star แชร์ให้ทีมของคุณ หรือเสนอข้อปรับปรุงผ่าน Issue/PR
