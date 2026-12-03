# NewLife.Cube (魔方) - biến một bảng cơ sở dữ liệu thành hệ thống quản trị hoàn chỉnh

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> Bản dịch này có thể lỗi thời; vui lòng tham khảo [English README](README.md) để có nội dung mới nhất.

**NewLife.Cube là một framework web .NET biến một bảng cơ sở dữ liệu thành một hệ thống quản trị sẵn sàng sử dụng.** Bạn đưa cho nó một lớp thực thể (hoặc trỏ nó tới một bảng); nó mang lại đăng nhập, người dùng, vai trò, menu, phân quyền theo từng thao tác, các trang danh sách/chi tiết/thêm/sửa/xóa, tìm kiếm, xuất dữ liệu, biểu đồ, nhật ký kiểm toán, đa người thuê và một Web API chuẩn. Bạn không phải viết dòng mã front-end nào.

Ba điểm làm nên khác biệt:

- **Định nghĩa trường một lần, mọi trang đều theo.** Backend công bố siêu dữ liệu trường tại `/meta`; mọi skin dựng danh sách, biểu mẫu, tìm kiếm và trang chi tiết từ đó. Thêm một cột vào thực thể là giao diện tự cập nhật.
- **Một backend, nhiều front-end.** Thế hệ 3 ưu tiên API và tách rời front-end. Cùng một backend chạy với skin Vue chính thức và 10 skin độc lập (React, Angular, Svelte, v.v.). Đổi một tham chiếu gói là đổi diện mạo.
- **Đã được kiểm chứng trong môi trường sản xuất.** Cùng một mã nguồn vận hành bản demo công khai <https://cube.newlifex.com> và trung tâm người dùng NewLife <https://sso.newlifex.com>. Tầng dữ liệu đã xử lý một bảng đơn lẻ 10 tỷ dòng.

**Mục lục**: [Những gì Cube làm được](#những-gì-cube-làm-được) · [Ảnh chụp màn hình](#ảnh-chụp-màn-hình) · [Cách sử dụng](#cách-sử-dụng) · [Hai thế hệ](#hai-thế-hệ) · [Ma trận skin](#ma-trận-skin) · [Trung tâm người dùng](#trung-tâm-người-dùng-newlife) · [Tài liệu](#tài-liệu)

## Những gì Cube làm được

| Bạn cần | Cube mang lại |
| --- | --- |
| Một backend quản trị cho các bảng của bạn | `EntityController<T>`: danh sách, chi tiết, thêm, sửa, xóa, xóa hàng loạt, tìm kiếm, xuất dữ liệu, biểu đồ và nhật ký thay đổi, chỉ từ một lớp controller |
| Người dùng, vai trò và phân quyền | Mô hình phân quyền người dùng/vai trò/menu/thao tác tích hợp sẵn. Người dùng đầu tiên trở thành quản trị viên |
| Trung tâm người dùng hoặc SSO | Máy chủ OAuth 2.0, client/máy chủ SSO, JWT, đăng nhập bên ngoài, MFA và xác minh qua email/SMS |
| SaaS đa người thuê | Một công tắc bật tách biệt người thuê, menu theo người thuê, trường theo người thuê và chuyển đổi người thuê khi đang chạy |
| API cho các client khác | CRUD RESTful, siêu dữ liệu trường `/meta`, tài liệu Swagger/Scalar và cấu trúc phản hồi chuẩn `ApiResponse` |
| Dữ liệu lớn | XCode ORM với phân mảnh tự động, tách đọc/ghi và cache tầng hai; đã kiểm chứng với một bảng 10 tỷ dòng |
| AI | Trợ lý tích hợp: trò chuyện, điền biểu mẫu, phân tích dữ liệu và truyền phát SSE |
| Đa ngôn ngữ | Bản địa hóa backend lúc chạy (32 ngôn ngữ) cùng từ điển front-end dùng chung 11 ngôn ngữ (`@newlifex/cube/i18n`); tên hệ thống, menu và các trường `/meta` theo ngôn ngữ của yêu cầu |
| Bất kỳ front-end nào | Skin Vue chính thức cùng 10 skin độc lập, tất cả đều vận hành trên cùng một siêu dữ liệu |

## Ảnh chụp màn hình

<p align="center">
  <a href="Doc/screenshots/en-US/workbench.png"><img src="Doc/screenshots/en-US/workbench.png" width="900" alt="Bảng làm việc"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/login.png"><img src="Doc/screenshots/en-US/login.png" width="420" alt="Đăng nhập"></a><br><sub>Đăng nhập · captcha / OAuth / người thuê</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/list.png"><img src="Doc/screenshots/en-US/list.png" width="480" alt="Danh sách"></a><br><sub>Danh sách · tìm kiếm / cột / dạng biểu đồ</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/form.png"><img src="Doc/screenshots/en-US/form.png" width="480" alt="Biểu mẫu"></a><br><sub>Biểu mẫu · điều khiển dựa trên siêu dữ liệu</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/user-center.png"><img src="Doc/screenshots/en-US/user-center.png" width="480" alt="Trung tâm tài khoản"></a><br><sub>Trung tâm tài khoản · hồ sơ & bảo mật</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/en-US/ai-assistant.png"><img src="Doc/screenshots/en-US/ai-assistant.png" width="480" alt="Trợ lý AI"></a><br><sub>Trợ lý AI · trò chuyện truyền phát & điền biểu mẫu</sub></td>
    <td align="center"><a href="Doc/screenshots/en-US/dark.png"><img src="Doc/screenshots/en-US/dark.png" width="480" alt="Giao diện tối"></a><br><sub>Giao diện tối</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/en-US/mobile.png"><img src="Doc/screenshots/en-US/mobile.png" width="220" alt="Di động"></a><br><sub>Bố cục di động</sub></td>
  </tr>
</table>

## Cách sử dụng

### Chạy trung tâm người dùng có sẵn trước

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

Mở URL in ra trong console và đăng nhập bằng `admin/admin`. Người dùng đầu tiên trở thành quản trị viên. Bạn có ngay một trung tâm người dùng đang chạy với người dùng, vai trò, menu, quyền, OAuth/SSO và nhật ký kiểm toán. Dự án không thêm thực thể, bảng hay controller demo nào; lần chạy đầu chỉ hiển thị các menu tích hợp **System** và **Cube management**.

### Tạo dự án của riêng bạn

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### Thêm một bảng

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

Đó là toàn bộ phần việc front-end. Cube sinh danh sách, biểu mẫu, tìm kiếm, trang chi tiết và API từ siêu dữ liệu của thực thể.

## Hai thế hệ

| | Thế hệ 2 (MVC) | Thế hệ 3 (API, khuyến nghị) |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| Kết xuất | Razor phía máy chủ | SPA tách rời front-end |
| Skin | ACE (mặc định) và Layui; 7 giao diện đóng băng | Vue chính thức + 10 skin độc lập |
| Phù hợp nhất | Các dự án MVC hiện hữu và trang kết xuất phía máy chủ | Dự án mới, nhiều front-end, di động và ứng dụng mini |
| Trung tâm người dùng | `CubeSSO` | `UserCenter` |

## Ma trận skin

### Thế hệ 2 (MVC): ACE và Layui là lựa chọn phổ biến

| Skin | Công nghệ | Vị trí | Trạng thái |
| --- | --- | --- | --- |
| **ACE** (mặc định) | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | Đang duy trì |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | Đang duy trì |
| AdminLTE, ElementUI, LayuiAdmin, Metronic, Metronic8, Tabler, Blazor | Razor | Kho này, các gói NuGet riêng | Đóng băng: chỉ biên dịch, không thêm tính năng mới |

### Thế hệ 3 (API): Vue chính thức + 10 skin độc lập

| Skin | Công nghệ | Kho |
| --- | --- | --- |
| **Vue** (chính thức) | Vue 3 + Element Plus | `NewLife.Cube.Vue` trong kho này |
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

> Mọi skin thế hệ 3 đều dùng chung siêu dữ liệu backend và gói npm dùng chung `@newlifex/cube`. Chỉ cần tham chiếu một gói (hoặc dự án) skin, Cube sẽ tự phát hiện; chọn skin đang dùng bằng thiết lập `SpaSkin`. `NewLife.Cube.Vue`, `NewLife.Cube.React`, `NewLife.Cube.ArcoVue` và `NewLife.Cube.Soybean` đã có trên NuGet; các skin còn lại được build từ kho riêng của chúng.

## Trung tâm người dùng NewLife

`UserCenter/` là một trung tâm người dùng có thể triển khai, xây trên thế hệ 3. Nó cố ý chỉ là một host mỏng: không có thực thể, bảng, controller demo hay model thử nghiệm tùy chỉnh — chỉ có khởi động, xác thực và hai menu tích hợp **System** và **Cube management**. Dữ liệu nghiệp vụ lấy từ các bảng Cube/SSO sẵn có, nên lần chạy đầu tiên đã có người dùng, vai trò, menu, quyền, OAuth/SSO, đa người thuê và kiểm toán bảo mật mà không cần di trú dữ liệu.

Mỗi kho skin thế hệ 3 đều phát hành cùng dự án `UserCenter` đã nối với skin đó. Muốn đổi diện mạo trung tâm người dùng, hãy phát hành `UserCenter` của kho tương ứng; cơ sở dữ liệu, quyền và dữ liệu giữ nguyên. Nhờ vậy một trung tâm người dùng có thể xoay 10 skin mà không cần di trú dữ liệu.

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

Đăng nhập mặc định: `admin/admin`; người dùng đầu tiên trở thành quản trị viên.

## Demo trực tuyến

| Trang | Nội dung |
| --- | --- |
| <https://cube.newlifex.com> | Demo thế hệ 3 với skin Vue chính thức |
| <https://sso.newlifex.com> | Trung tâm người dùng NewLife (bản MVC, đang được thay bằng `UserCenter`) |
| <https://cube3.newlifex.com> | Tài liệu API với Swagger và Scalar |

## Nền tảng hỗ trợ

| Hạng mục | Phạm vi |
| --- | --- |
| Framework đích | net6.0, net7.0, net8.0, net9.0, net10.0, net11.0 |
| Hệ điều hành và CPU | Windows, Linux, macOS; x64, x86, arm64, arm, loongarch64, riscv64, s390x |
| Cơ sở dữ liệu | MySql, SQLite, SqlServer, Oracle, PostgreSql, SqlCe, Access, DM |
| NativeAOT | 21 kịch bản smoke cho phần nền tảng không thuộc MVC, chạy theo cặp JIT/AOT |

## Tài liệu

- Hướng dẫn Cube: <https://newlifex.com/cube>
- Hướng dẫn XCode: <https://newlifex.com/xcode>
- Hướng dẫn thư viện lõi: <https://newlifex.com/core>
- Yêu cầu, danh sách tính năng và kiến trúc (tiếng Trung): [`Doc/`](Doc/)

## Đóng góp

- Phần front-end: đọc [`Doc/规范/前端.md`](Doc/规范/前端.md) trước.
- Build và kiểm thử: `dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release` và `dotnet test XUnitTest -c Release`.
- Issue mới: mô tả kịch bản, kỳ vọng và cách tái hiện; nêu quy mô dữ liệu với các chủ đề hiệu năng.
- Skin mới: đặt trong một kho riêng kèm README giải thích cách build.
- Đảm bảo mọi framework đích đều biên dịch được trước khi gửi.

## Bản đồ hệ sinh thái

NewLife là một hệ sinh thái phân tầng gồm các dự án mã nguồn mở được đánh phiên bản độc lập. Bản đồ dưới đây được dùng nguyên văn ở mọi kho NewLife; mỗi dự án liên kết tới kho của nó và gói NuGet chính.

| Dự án | Chức năng | Lượt tải |
| --- | --- | --- |
| **Nền tảng** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Ghi log, cấu hình, cache, mạng, tuần tự hóa, lập lịch và tracing APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dữ liệu: bảng đơn ở quy mô hàng chục tỷ dòng, tự động phân mảnh, tách đọc-ghi, hơn 10 cơ sở dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Thư viện mạng hiệu năng cao: 1,77 triệu pps / 14,5 Gbps trên một máy (TCP 1KB, 2026-10), 4 triệu kết nối TCP dài hạn. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Giao tiếp giao thức và khung RPC cho ứng dụng client/server và thiết bị IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Cài đặt ứng dụng .NET như daemon của hệ điều hành: dịch vụ Windows và systemd trên Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Mẫu dự án `dotnet new` cho console, web, API, dịch vụ, dữ liệu và IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dữ liệu & nhắn tin** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis với độ trễ micro giây, hàng triệu thao tác/giây và hàng đợi thông điệp tích hợp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ thuần managed cho Apache RocketMQ và Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Client và máy chủ MQTT, bao gồm kết nối Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Cơ sở dữ liệu lai viết bằng C#: nhúng hoặc qua mạng, quan hệ, chuỗi thời gian, hàng đợi thông điệp và KV trong một. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Trình điều khiển MySql và lớp trợ giúp xây trên ngăn xếp dữ liệu NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Trình điều khiển TDengine ADO.NET thuần managed với truyền tải REST, WebSocket và RPC gốc, không phụ thuộc native. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Trình điều khiển Presto/Trino ADO.NET thuần C# không phụ thuộc bên thứ ba, tích hợp ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & phân tán** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Khung nền tảng quản trị nhanh: phân quyền, SSO, máy chủ OAuth và khung CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Mẫu front-end tách rời cho Cube: backend WebAPI kèm Swagger cùng client React, Vue và Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Nền tảng dịch vụ phân tán: quản lý nút, APM, trung tâm cấu hình, đăng ký và trung tâm phát hành. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Nền tảng lập lịch tác vụ phân tán và dữ liệu thời gian thực với phân mảnh, thử lại và backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & thị giác** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Client thống nhất cho 46 nhà cung cấp LLM cùng ChatAI, ứng dụng chat web sẵn sàng chạy. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Nền tảng xử lý ảnh thuần managed: mô hình pixel, khế ước codec, vẽ và siêu dữ liệu không phụ thuộc native. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Thuật toán thị giác: OCR, mã vạch, phát hiện đối tượng và nhận diện khuôn mặt trên nền NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Học máy dạng bảng cho .NET: biến bảng cơ sở dữ liệu và trang tính Excel thành mô hình dự đoán và phân loại có thể triển khai. | — |
| **Công nghiệp & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Thư viện chuẩn IoT định nghĩa khế ước giao thức và trừu tượng thiết bị. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Triển khai Modbus TCP/RTU/ASCII trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Giao thức PLC Siemens trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Giao thức PLC Omron trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Giao thức PLC Mitsubishi Melsec trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Trình điều khiển giao tiếp PLC Schneider xây trên Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Client OPC cho truy cập dữ liệu công nghiệp. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Ngăn xếp giao thức tự động hóa tòa nhà BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Giao thức diện rộng công suất thấp LoRaWAN cho kết nối IoT tầm xa. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Nền tảng IoT mã nguồn mở nhẹ với quản lý gateway và thiết bị. | — |
| **Telematics xe cộ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Giao thức định vị xe JT/T 808: hơn 70 thân thông điệp, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Giao thức nền tảng-nền tảng JT/T 809 cho cơ quan quản lý giao thông. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video trên xe JT/T 1078: phân tích RTP, remux FLV/fMP4 và phát trực tiếp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Thành phần miền** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Một gói cho Excel, Word, PPT, PDF và hơn 15 định dạng tài liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Âm thanh đa nền tảng: codec, I/O thiết bị, DSP, container và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, định dạng container, xử lý khung hình và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Giao diện thống nhất trên Baidu, AMap, Tencent và Tianditu với mã hóa địa lý và chuyển đổi tọa độ. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Định vị địa lý IPv4 với cơ sở dữ liệu ánh xạ bộ nhớ ngoại tuyến và API trực tuyến dự phòng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Thư viện nhận diện ngày lễ và ngày làm bù của Trung Quốc với dữ liệu theo năm tích hợp và hỗ trợ lễ âm lịch, hoàn toàn ngoại tuyến. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Công cụ & sản phẩm** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Hộp công cụ nhà phát triển: mạng, cổng nối tiếp, mã hóa, regex, Modbus và MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Tiện ích mở rộng kiểm thử đơn vị: lớp cơ sở test, test hướng dữ liệu và trợ giúp tiêm phụ thuộc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Hệ thống quản lý mã nguồn Git tự lưu trữ. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Tự động cài đặt .NET runtime phù hợp khi được khởi chạy từ host cũ hơn. | — |

> Huy hiệu hiển thị gói chính của mỗi dự án; các gói theme, tiện ích mở rộng và vệ tinh được liệt kê trên trang NuGet tương ứng. Hơn 30 gói không có trong danh sách này (FTP, tiện ích Office, trình điều khiển giao thức, v.v.) có tại [tổ chức NewLifeX](https://github.com/NewLifeX) và trên [newlifex.com](https://newlifex.com).

## Nhóm

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Thành lập năm 2002, nhóm NewLife đã dành hơn hai thập kỷ cho hệ sinh thái .NET và IoT, duy trì gần 100 dự án mã nguồn mở (44 dự án là nòng cốt của bản đồ này) và cung cấp giải pháp phần cứng, phần mềm tích hợp cho các ngành điện lực, logistics, y tế, điều khiển công nghiệp và internet. Chúng tôi theo đuổi phương châm “học vấn không phân thứ bậc — tinh thông ắt được tôn trọng”.

Các thành phần mã nguồn mở đã được tải <!--nuget-total:start-->6.48M<!--nuget-total:end--> lần từ NuGet (toàn hệ sinh thái, tính đến 2026-10).

Website: https://newlifex.com · Tổ chức mã nguồn mở: https://github.com/NewLifeX

<details>
<summary>Tài khoản WeChat chính thức: 智能大石头 (quét mã để theo dõi)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Giấy phép

Dự án này được cấp phép theo [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); chứng chỉ strong-name `newlife.snk` được công bố để bạn có thể tự biên dịch và thay thế assembly, và mã nguồn có thể được sửa đổi, phân phối lại mà không cần ghi công.

> Nếu dự án này hữu ích với bạn, hãy tặng nó một Star, chia sẻ với đồng nghiệp hoặc góp ý cải tiến qua Issue/PR.
