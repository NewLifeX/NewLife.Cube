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

ระบบนิเวศ NewLife แบ่งชั้นตามการพึ่งพา แต่ละโปรเจ็กต์มีเวอร์ชันและรอบการออกรุ่นเป็นของตนเอง แผนผังด้านล่างเหมือนกันทุกคำในทุกคลังของ NewLife; แต่ละโปรเจ็กต์ลิงก์ไปยังคลังโค้ดและแพ็กเกจ NuGet ที่ตรงกัน

| โปรเจ็กต์ | หน้าที่ | ดาวน์โหลด |
| --- | --- | --- |
| **รากฐาน** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | ไลบรารีหลักของระบบนิเวศ NewLife: รวมการบันทึก (logging), การกำหนดค่า, แคช, เครือข่าย, การทำให้เป็นอนุกรม (serialization), การจัดตารางเวลา และ APM tracing ไว้ในที่เดียว เน้นประสิทธิภาพสูงและการจัดสรรหน่วยความจำต่ำ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | มิดเดิลแวร์ข้อมูล .NET ประสิทธิภาพสูง: ใช้แคชหลายระดับ การแบ่งตารางและฐานข้อมูลอัตโนมัติ และการสืบค้นแบบ strongly typed เพื่อรองรับตารางเดียวระดับหมื่นล้านแถว ทำงานร่วมกับฐานข้อมูลหลายสิบชนิด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | ไลบรารีสื่อสารเครือข่าย .NET ประสิทธิภาพสูง รองรับ TCP/UDP และ SRMP วัดได้จริงบนเครื่องเดียว 1.77 ล้าน pps และการเชื่อมต่ออายุยาว 4 ล้านรายการ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | กรอบการสื่อสารระยะไกล .NET แบบรวมศูนย์: ใช้ SRMP, HTTP และ WebSocket รองรับ RPC, การพุชแบบสตรีม, การส่งคำสั่งไปยังอุปกรณ์ และการอัปเดตอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | กรอบบริการข้ามแพลตฟอร์มสำหรับแอปพลิเคชัน .NET ที่ทำงานแบบต่อเนื่อง: ติดตั้งโปรแกรมเป็นบริการของระบบ มีทั้งการเริ่ม/หยุด, การเฝ้าติดตาม, การรีสตาร์ต และการฟื้นตัวอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | ชุดเทมเพลต dotnet new สำหรับโปรเจ็กต์ NewLife: ครอบคลุมระบบหลังบ้านผู้ดูแล, WebApi, เลเยอร์ข้อมูล, งานพื้นหลัง, ดีมอนระบบ และบริการเครือข่าย | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **ที่เก็บข้อมูลและข้อความ** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | ไคลเอนต์ Redis .NET ประสิทธิภาพสูง: ความหน่วงระดับไมโครวินาที พร้อมพูลการเชื่อมต่อและคิวข้อความในตัว รองรับ Redis ของ Alibaba Cloud, Tencent Cloud และ Huawei Cloud | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | ไคลเอนต์ RocketMQ .NET แบบ managed ล้วน: รองรับการเชื่อมต่อทั้งโปรโตคอล Remoting และ gRPC ไม่มีดีเพนเดนซีจากบุคคลที่สาม รองรับ Apache RocketMQ และคิวข้อความบนคลาวด์หลายเจ้า | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | การใช้งานโปรโตคอล MQTT ที่ไม่มีดีเพนเดนซีจากบุคคลที่สาม: แพ็กเกจเดียวมีทั้งไคลเอนต์และ Broker ครอบคลุม 3.1 ถึง 5.0 พร้อมคลัสเตอร์ การบริดจ์ และเอนจินกฎในตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | ฐานข้อมูลไฮบริด C# ล้วน: ทำงานได้ทั้งแบบฝังตัวและแบบเครือข่าย เอนจินเดียวผสานรีเลชัน, อนุกรมเวลา, คิวข้อความ และคีย์-แวลู เพียงคัดลอกโฟลเดอร์ก็สำรองข้อมูลและย้ายระบบได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | ไดรเวอร์ MySQL ADO.NET แบบ C# ล้วนและไม่มีดีเพนเดนซีจากบุคคลที่สาม: เพิ่มปริมาณงานด้วยการเขียนแบบกลุ่มผ่านไปป์ไลน์และการทำงานแบบอะซิงโครนัสทั้งสาย รองรับ XCode และ EF | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | ไดรเวอร์ TDengine ADO.NET แบบ C# ล้วน: เลือก REST, WebSocket หรือ RPC แบบเนทีฟอัตโนมัติตามที่อยู่ โดยสองแบบแรกไม่ต้องใช้ไลบรารีไดนามิกในเครื่อง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | ไดรเวอร์ ADO.NET แบบ C# ล้วนและไม่มีดีเพนเดนซีจากบุคคลที่สาม: แพ็กเกจเดียวใช้ได้กับทั้ง PrestoDB และ Trino ปรับให้เข้ากับ XCode ก่อน และรองรับ EF Core/EF6 แบบอ่านอย่างเดียว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **เว็บและระบบกระจาย** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | โครงสร้างพื้นฐานสำหรับพัฒนาระบบหลังบ้าน .NET อย่างรวดเร็ว: เพียงกำหนดเอนทิตีก็ได้ระบบหลังบ้านผู้ดูแลที่มีสิทธิ์ผู้ใช้และ API มาตรฐาน พร้อม SSO, เซิร์ฟเวอร์ OAuth และความสามารถหลายผู้เช่าในตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | สกินฟรอนต์เอนด์ Vue 3 + Element Plus ของ Cube: เมื่อแบ็กเอนด์กำหนดคอนโทรลเลอร์และเมทาดาทาของฟิลด์ ก็ได้หน้าจอ CRUD ที่ใช้งานได้ รองรับการเขียนทับบางส่วนและการประกอบแบบไมโครฟรอนต์เอนด์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | สกินฟรอนต์เอนด์ React 19 + Ant Design 6 ของ Cube: สร้างรายการและฟอร์มตามเมทาดาทาฟิลด์จากแบ็กเอนด์ เพียงเพิ่มแพ็กเกจคู่กับ NewLife.Cube ก็ได้ระบบหลังบ้านผู้ดูแลที่สมบูรณ์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | รวมการค้นหาบริการ, การกำหนดค่า, การเฝ้าติดตาม, การเผยแพร่ และเกตเวย์ของแอปพลิเคชันแบบกระจายไว้ในแพลตฟอร์มเดียว เพียงเพิ่มโค้ดสองบรรทัดในแอปและติดตั้งเอเจนต์หนึ่งตัวบนโหนดก็เชื่อมต่อได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | แพลตฟอร์มจัดงานแบบกระจายและการคำนวณข้อมูลแบบเรียลไทม์บน .NET ล้วน: แบ่งงานใหญ่เป็นชาร์ดที่ประมวลผลขนานกัน ลองใหม่เมื่อล้มเหลวอัตโนมัติ ฝั่งธุรกิจเพียงเขียน Handler เดียว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI ส่วนติดต่อผู้ใช้และ Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | ไลบรารีพื้นฐาน AI โอเพนซอร์สสำหรับ .NET: ใช้อินเทอร์เฟซ IChatClient แบบรวมศูนย์เชื่อมต่อผู้ให้บริการโมเดล 47 ราย พร้อมความสามารถเรียกใช้ฟังก์ชัน, MCP, มัลติโมดัล และหลายเอเจนต์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | ระบบสนทนาเว็บมาตรฐานโอเพนซอร์สและเกตเวย์ AI ที่สร้างบน NewLife.AI: มีการสนทนาหลายโมเดล, การจัดการทักษะและการใช้งาน และติดตั้งแยกได้หรือฝังใน ASP.NET Core | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | ไลบรารีพื้นฐานภาพ .NET แบบ managed ล้วน: เข้ารหัส/ถอดรหัสหลายรูปแบบ, ประมวลผลพิกเซล และเรนเดอร์ 2D ได้โดยไม่ต้องใช้คอมโพเนนต์กราฟิกของระบบ รองรับ NativeAOT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | กรอบอินเทอร์เฟซข้ามแพลตฟอร์มสำหรับ HMI งานควบคุมอุตสาหกรรม, แผงเฝ้าติดตาม และสำนักงานที่ใช้เทคโนโลยีภายในประเทศ: ให้โครงสร้างอินเทอร์เฟซ, เลย์เอาต์, สไตล์ และการกำหนดเส้นทางอินพุตแบบ managed ล้วน ใช้การเชื่อมต่อเนทีฟก่อนและวาดเองเป็นทางสำรอง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | ไลบรารีเข้าใจภาพสำหรับ .NET: เปลี่ยนพิกเซลเป็นผลลัพธ์ข้อความ, บาร์โค้ด, วัตถุ และใบหน้าที่ค้นหาและใช้ตัดสินใจได้ โดยเปลี่ยนเอนจินการจดจำได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | ไลบรารีแมชชีนเลิร์นนิงสำหรับข้อมูลตารางและข้อมูลสตรีมบน .NET: เปลี่ยนตารางธุรกิจเป็นโมเดลที่นำไปใช้ได้ในสี่ขั้นตอน คือดึงข้อมูล, ฝึก, บันทึก และพยากรณ์ และใช้ผลการฝึกจากภายนอกซ้ำได้ผ่าน ONNX | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **อุตสาหกรรมและ IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | ไลบรารีมาตรฐาน IoT: กำหนดอินเทอร์เฟซไดรเวอร์, โมเดลอุปกรณ์ และสัญญาการขนส่งแบบรวมศูนย์ แยกแพลตฟอร์ม IoT ออกจากไดรเวอร์ฮาร์ดแวร์ และมีไดรเวอร์ทั่วไปอย่างพอร์ตอนุกรม, TCP และ HTTP | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | ไลบรารีโปรโตคอล Modbus สำหรับงานภาคสนามอุตสาหกรรม: มีทั้งฝั่งมาสเตอร์และสเลฟ ครอบคลุม 19 ฟังก์ชันโค้ดและการขนส่ง TCP/UDP/RTU/ASCII รองรับการรวมที่อยู่ที่ต่อเนื่องกันเพื่อเก็บข้อมูลแบบกลุ่ม | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | ไลบรารีโปรโตคอล Siemens S7: เข้าถึงซีรีส์ S7-200 ถึง S7-1500 แบบ managed ล้วน รองรับการอ่าน/เขียน DB และพื้นที่อินพุต/เอาต์พุต มี PLC simulator ในตัว และใช้เป็นไดรเวอร์มาตรฐาน IoT ได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | ไลบรารีโปรโตคอล PLC ของ Omron: รองรับทั้งรุ่นอีเทอร์เน็ตและพอร์ตอนุกรมด้วย FINS/TCP, FINS/UDP และ HostLink อ่าน/เขียนพื้นที่หน่วยความจำและเฝ้าติดตามอุปกรณ์ได้โดยไม่ต้องมีดีเพนเดนซีจากบุคคลที่สาม | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | ไลบรารีสื่อสาร PLC Mitsubishi: ครอบคลุมซีรีส์ FX, Q และ iQ-R ด้วย FxLinks ผ่านพอร์ตอนุกรมและเฟรมอีเทอร์เน็ต MC, SLMP เป็น managed ล้วนและไม่พึ่งพาไลบรารีที่ต้องซื้อลิขสิทธิ์เชิงพาณิชย์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | ไดรเวอร์สื่อสาร PLC Schneider: แปลงที่อยู่เนทีฟอย่าง %MW, %M, %I, %QW บน Modbus TCP ซ่อนรายละเอียดโปรโตคอลด้วยการอ่าน/เขียนแบบแท็กและการแปลงชนิดข้อมูลอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | ไดรเวอร์โปรโตคอล OPC UA และ OPC DA: รวมเซิร์ฟเวอร์ OPC ทั้งสองแบบเป็นอินเทอร์เฟซอ่าน/เขียนจุดข้อมูล IoT เดียวกัน ส่งผลลัพธ์พร้อม quality code และ timestamp เพื่อการควบคุมกระบวนการและการเก็บข้อมูลในงานผลิต | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | สแตกโปรโตคอล BACnet/IP สำหรับระบบอัตโนมัติในอาคาร: พัฒนาแบบ managed ล้วน รองรับการค้นหาอุปกรณ์, อ่าน/เขียนพร็อพเพอร์ตี้, การสมัครรับการเปลี่ยนแปลง COV และการจัดการสัญญาณเตือน มีทั้งไคลเอนต์และเซิร์ฟเวอร์ และใช้เป็นไดรเวอร์แพลตฟอร์ม IoT ได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | สแตกครบทั้ง Network Server และ Application Server ของ LoRaWAN: พัฒนาด้วย C# ล้วน รองรับเกตเวย์ Semtech และครอบคลุมการเข้าร่วมเครือข่าย OTAA/ABP, การจัดส่งขาลง Class A/C และการบันทึกข้อมูลถาวร | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | แพลตฟอร์ม IoT และเกตเวย์เอจแบบเบา: เก็บข้อมูลอุปกรณ์ด้วยไดรเวอร์ NewLife.IoT แล้วรายงานผ่าน HTTP/MQTT พร้อมส่งคำสั่งควบคุมกลับไป ใช้เป็นโครงตั้งต้นสำหรับแพลตฟอร์มที่กำหนดเองได้ | — |
| **โทรมาติกส์ยานพาหนะ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | ครบทั้งสายสำหรับระบุตำแหน่งและเฝ้าติดตามยานพาหนะตาม JT/T 808: ครอบคลุมโปรโตคอลสามรุ่น 2011/2013/2019 และข้อความ 70+ แบบ พร้อมเกตเวย์ TCP, ระบบจัดการบนเว็บ และบริการฝั่งรับข้อมูล | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | โปรโตคอลเชื่อมต่อแพลตฟอร์มตามมาตรฐาน JT/T 809: มีทั้งไคลเอนต์และเซิร์ฟเวอร์สำหรับแพลตฟอร์มกำกับดูแลการขนส่งระดับสูงและระดับล่าง รองรับการเข้ารหัสลิงก์ ครอบคลุมข้อความธุรกิจครบสามรุ่น 2011/2013/2019 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | โปรโตคอลวิดีโอในรถ JT/T 1078: แยกวิเคราะห์ RTP และเปลี่ยนคอนเทนเนอร์เป็น FLV/fMP4 ให้การเชื่อมต่อ TCP/UDP, การถ่ายทอดสดผ่าน HTTP/WebSocket และการเล่นไฟล์บันทึกย้อนหลัง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **คอมโพเนนต์เฉพาะทาง** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | ไลบรารีเอกสารสำนักงานโอเพนซอร์สสำหรับ .NET: อ่านและเขียน Excel, Word, PPT, PDF และรูปแบบอื่น ๆ ได้อย่างเป็นเอกภาพโดยไม่ต้องมีดีเพนเดนซีภายนอก และมีสแนปช็อตโครงสร้างกับการแพตช์ตามจุดอ้างอิงสำหรับการแก้ไขด้วย AI | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | ไลบรารีประมวลผลเสียงข้ามแพลตฟอร์มสำหรับ .NET: เน้น managed ล้วนในการเข้ารหัส/ถอดรหัส, DSP, การประมวลผลเสียงขั้นต้น และการอ่าน/เขียนคอนเทนเนอร์ โดยประกอบห่วงโซ่สัญญาณได้อย่างอิสระ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | ไลบรารีวิดีโอ .NET สำหรับการเฝ้าติดตาม IoT และสื่อสตรีมมิ่งแบบเรียลไทม์: จัดการการเข้ารหัส/ถอดรหัส, คอนเทนเนอร์ และการส่งสตรีมด้วย API ระดับเฟรม ครอบคลุมสถานการณ์วิดีโอเช่น ONVIF และ GB/T 28181 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | รวมบริการภูมิศาสตร์ Baidu, AMap, Tencent และ Tianditu ไว้ใต้อินเทอร์เฟซ IMap เดียว มีการแปลงพิกัดไป-กลับและการตัดวงจรสำหรับหลายคีย์ในตัว เปลี่ยนผู้ให้บริการโดยไม่ต้องแก้โค้ดธุรกิจ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | ไลบรารีระบุถิ่นที่อยู่ IPv4 สำหรับฝั่งเซิร์ฟเวอร์: โหมดออฟไลน์ค้นหาแบบไบนารีบนไฟล์ memory-mapped เพื่อเลี่ยงการโหลดทั้งตาราง โหมดออนไลน์เป็นทางเลือกและมีแคช และไฟล์ข้อมูลอัปเดตอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | ไลบรารีวันหยุดจีนแบบออฟไลน์สำหรับการลงเวลา, การจัดกะ และการคิดค่าบริการ: มีข้อมูลวันหยุดและวันชดเชยในตัว คำนวณปีในอนาคตได้ พร้อมปฏิทินจันทรคติและ 24 ฤดูกาลตามปฏิทินจีน | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **เครื่องมือและผลิตภัณฑ์** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | กล่องเครื่องมือออฟไลน์ข้ามแพลตฟอร์มสำหรับนักพัฒนาและฝ่ายปฏิบัติการ: รวมความสามารถทั่วไป เช่น การสร้างโค้ด, การดีบักเครือข่ายและอุปกรณ์อุตสาหกรรม, การเข้ารหัส/ถอดรหัส, regex และการประมวลผลข้อความ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | ไลบรารีควบคุมลำดับการรันการทดสอบ xUnit: รองรับการรันตามลำดับในซอร์สโค้ด หรือระบุลำดับความสำคัญด้วยแอตทริบิวต์ TestOrder เพื่อให้เทสที่มีการพึ่งพากันทำงานตามที่คาดไว้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | โฮสต์เซิร์ฟเวอร์พร็อกซี: กระบวนการเดียวโฮสต์การส่งต่อพอร์ต NAT และพร็อกซี HTTP แบบไปข้างหน้าและย้อนกลับพร้อมกัน ติดตั้งเป็นบริการของระบบได้ รองรับการอัปเดตการกำหนดค่าแบบร้อนและ NativeAOT | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | แพลตฟอร์ม Git ที่โฮสต์เองพร้อมใช้งานทันที: รองรับคลังแบบสาธารณะและส่วนตัว พร้อมสิทธิ์สองระดับคือทีมและบุคคล มีการเรียกดูโค้ด, การตรวจสอบ Blame และการตรวจสอบการกระทำย้อนหลังในตัว | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | ตัวติดตั้งรันไทม์ .NET ที่เปิดจากโฮสต์รุ่นเก่าได้: เลือกเวอร์ชัน LTS/STS ตามระบบและติดตั้งแบบเงียบอัตโนมัติ ครอบคลุม Windows และ Linux รุ่นเก่า | — |

> ป้ายแสดงแพ็กเกจ NuGet หลักของแต่ละโปรเจ็กต์; OPC แสดงแพ็กเกจ UA และ DA เคียงกัน แพ็กเกจธีม แพ็กเกจส่วนขยาย และแพ็กเกจดาวเทียมอื่น ๆ ดูได้ที่หน้า NuGet ของแต่ละโปรเจ็กต์ คอมโพเนนต์อื่นที่ไม่ได้ระบุในตารางนี้ (ส่วนขยาย Office, ไดรเวอร์โปรโตคอลและสกินต่าง ๆ) ดูได้ที่[องค์กร NewLifeX](https://github.com/NewLifeX) และ [newlifex.com](https://newlifex.com)

## ทีมงาน

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

ทีม NewLife ก่อตั้งในปี 2002 และใช้เวลากว่าสองทศวรรษในระบบนิเวศเทคโนโลยี .NET, IoT และ AI ดูแลโปรเจ็กต์โอเพนซอร์สเกือบ 100 โปรเจ็กต์ (ในจำนวนนี้ 48 โปรเจ็กต์เป็นโครงการหลักที่อยู่ในแผนผังระบบนิเวศ) เรายึดคติว่า "การเรียนรู้ไม่มีอาวุโส ผู้เชี่ยวชาญคือผู้ที่ได้รับความนับถือ"

โปรเจ็กต์โอเพนซอร์สครอบคลุมอุตสาหกรรมต่าง ๆ เช่น พลังงาน, โลจิสติกส์และการขนส่งด่วน, การแพทย์และสุขภาพ, อิเล็กทรอนิกส์ยานยนต์, การควบคุมอุตสาหกรรม, การศึกษา, อีคอมเมิร์ซข้ามพรมแดน, การบริหารองค์กร, อินเทอร์เน็ต, บิ๊กดาต้า และเทคโนโลยีสารสนเทศภายในประเทศ โดยมอบโซลูชันแบบบูรณาการทั้งซอฟต์แวร์และฮาร์ดแวร์ให้กับอุตสาหกรรมเหล่านี้

คอมโพเนนต์โอเพนซอร์สถูกดาวน์โหลดสะสม <!--nuget-total:start-->6.97M<!--nuget-total:end--> ครั้งจาก NuGet (นับทั้งระบบนิเวศ ณ 2026-12)

เว็บไซต์: https://newlifex.com · องค์กรโอเพนซอร์ส: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>บัญชีทางการ WeChat: 智能大石头 (สแกนเพื่อติดตาม)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## สัญญาอนุญาต

โปรเจ็กต์นี้อยู่ภายใต้สัญญาอนุญาต [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); ใบรับรอง strong-name `newlife.snk` ถูกเผยแพร่เพื่อให้คุณบิลด์และแทนที่แอสเซมบลีได้เอง และซอร์สโค้ดสามารถแก้ไขและแจกจ่ายต่อได้โดยไม่ต้องระบุที่มา

> หากโปรเจ็กต์นี้มีประโยชน์กับคุณ ยินดีต้อนรับให้กด Star แชร์ให้ทีมของคุณ หรือเสนอข้อปรับปรุงผ่าน Issue/PR
