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

Hệ sinh thái NewLife được phân lớp theo phụ thuộc, mỗi dự án có phiên bản riêng và phát hành độc lập. Bản đồ dưới đây được dùng nguyên văn trong mọi kho NewLife; mỗi dự án liên kết tới kho mã nguồn và gói NuGet tương ứng.

| Dự án | Chức năng | Lượt tải |
| --- | --- | --- |
| **Nền tảng cơ sở** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Thư viện lõi nền tảng của hệ sinh thái NewLife: cung cấp thống nhất các tính năng ghi log, cấu hình, cache, mạng, tuần tự hóa, lập lịch định kỳ và theo vết APM, cân bằng giữa hiệu năng cao và cấp phát thấp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dữ liệu .NET hiệu năng cao: dùng cache nhiều tầng, tự động chia bảng và chia cơ sở dữ liệu, truy vấn kiểu mạnh để hỗ trợ bảng đơn quy mô hàng chục tỷ dòng, tương thích hàng chục loại cơ sở dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Thư viện truyền thông mạng .NET hiệu năng cao, hỗ trợ giao thức TCP/UDP và SRMP, đo thực tế trên một máy đạt 1,77 triệu pps và 4 triệu kết nối dài hạn. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Khung truyền thông từ xa thống nhất cho .NET: dùng SRMP, HTTP và WebSocket để truyền tải RPC, đẩy dữ liệu dạng luồng, gửi lệnh xuống thiết bị và tự động cập nhật. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Khung dịch vụ đa nền tảng cho ứng dụng .NET chạy lâu dài: cài chương trình thành dịch vụ hệ thống, cung cấp thống nhất khởi động/dừng, giám sát, khởi động lại và tự phục hồi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Bộ mẫu dotnet new cho các dự án NewLife: gồm trang quản trị, WebApi, tầng dữ liệu, tác vụ nền, dịch vụ hệ thống và dịch vụ mạng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Lưu trữ dữ liệu & nhắn tin** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis .NET hiệu năng cao: độ trễ cỡ micro giây, tích hợp sẵn connection pool và hàng đợi thông điệp, tương thích với Redis trên Alibaba Cloud, Tencent Cloud và Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ .NET thuần managed: hỗ trợ truy cập qua cả hai giao thức Remoting và gRPC, không phụ thuộc bên thứ ba, tương thích với Apache RocketMQ và nhiều dịch vụ hàng đợi thông điệp trên đám mây. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Triển khai giao thức MQTT không phụ thuộc bên thứ ba: cùng một gói cung cấp client và Broker, hỗ trợ từ phiên bản 3.1 đến 5.0, tích hợp sẵn cụm máy chủ, cầu nối và bộ máy luật. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Cơ sở dữ liệu lai thuần C#: chạy ở cả chế độ nhúng và qua mạng, một bộ máy hợp nhất cơ sở dữ liệu quan hệ, chuỗi thời gian, hàng đợi thông điệp và lưu trữ khóa-giá trị; chỉ cần sao chép thư mục là có thể sao lưu và di chuyển. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Trình điều khiển MySQL ADO.NET thuần C#, không phụ thuộc bên thứ ba: tăng thông lượng bằng ghi hàng loạt theo pipeline và xử lý bất đồng bộ xuyên suốt, hỗ trợ XCode và EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Trình điều khiển TDengine ADO.NET thuần C#: tự động chọn REST, WebSocket hoặc RPC gốc theo địa chỉ; hai cách đầu không cần thư viện động trên máy. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Trình điều khiển ADO.NET thuần C#, không phụ thuộc bên thứ ba: một gói tương thích cả PrestoDB và Trino, ưu tiên tích hợp XCode và hỗ trợ EF Core/EF6 ở chế độ chỉ đọc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & phân tán** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Hạ tầng phát triển nhanh trang quản trị cho .NET: chỉ cần định nghĩa thực thể là có trang quản trị kèm phân quyền người dùng và API chuẩn; tích hợp sẵn SSO, máy chủ OAuth và khả năng multi-tenant. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Skin giao diện Vue 3 + Element Plus cho Cube: sau khi định nghĩa controller và siêu dữ liệu trường ở backend là có trang CRUD sử dụng được, hỗ trợ ghi đè cục bộ và lắp ghép micro-frontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Skin giao diện React 19 + Ant Design 6 cho Cube: sinh danh sách và biểu mẫu theo siêu dữ liệu trường ở backend; kết hợp với NewLife.Cube, chỉ cần thêm gói là có ngay trang quản trị hoàn chỉnh. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Gom đăng ký và khám phá dịch vụ, cấu hình, giám sát, phát hành và gateway của ứng dụng phân tán vào một nền tảng; ứng dụng chỉ cần thêm hai dòng mã, mỗi nút chỉ cần cài một agent là có thể kết nối vào. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Nền tảng lập lịch tác vụ phân tán và tính toán dữ liệu thời gian thực thuần .NET: chia tác vụ lớn thành các phân mảnh song song, tự động thử lại khi thất bại; phía nghiệp vụ chỉ cần viết một Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, giao diện & thị giác** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Thư viện AI mã nguồn mở cho .NET: dùng giao diện IChatClient thống nhất để kết nối 47 nhà cung cấp dịch vụ mô hình, cung cấp tính năng gọi hàm, MCP, đa phương thức và đa tác nhân. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Hệ thống hội thoại Web tiêu chuẩn mã nguồn mở và AI gateway dựa trên NewLife.AI: cung cấp hội thoại đa mô hình, kỹ năng và quản lý mức sử dụng; có thể triển khai độc lập hoặc nhúng vào ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Thư viện nền tảng hình ảnh .NET thuần managed: không cần thành phần đồ họa hệ thống vẫn mã hóa/giải mã đa định dạng, xử lý điểm ảnh và kết xuất 2D; hỗ trợ NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Khung giao diện đa nền tảng cho HMI công nghiệp, bảng giám sát và văn phòng trên nền công nghệ nội địa: cung cấp cây giao diện, bố cục, kiểu dáng và định tuyến đầu vào thuần managed; ưu tiên cầu nối native, tự vẽ làm phương án dự phòng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Thư viện hiểu thị giác cho .NET: biến điểm ảnh thành kết quả văn bản, mã vạch, đối tượng và khuôn mặt có thể tìm kiếm, phục vụ ra quyết định; có thể thay thế bộ máy nhận dạng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Thư viện học máy cho dữ liệu dạng bảng và dữ liệu luồng trên .NET: biến bảng nghiệp vụ thành mô hình có thể triển khai qua bốn bước lấy dữ liệu, huấn luyện, lưu và dự đoán; tái sử dụng kết quả huấn luyện bên ngoài qua ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Công nghiệp & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Thư viện chuẩn IoT: định nghĩa giao diện trình điều khiển, mô hình thiết bị (thing model) và khế ước truyền tải thống nhất, tách nền tảng IoT khỏi trình điều khiển phần cứng, đồng thời cung cấp các trình điều khiển phổ biến cho cổng nối tiếp, TCP, HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Thư viện giao thức Modbus cho hiện trường công nghiệp: đầy đủ cả phía master và slave, bao gồm 19 mã chức năng và truyền tải TCP/UDP/RTU/ASCII, hỗ trợ gom các địa chỉ liên tiếp để thu thập hàng loạt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Thư viện giao thức S7 của Siemens: truy cập thuần managed các dòng S7-200 đến S7-1500, hỗ trợ đọc/ghi vùng DB và vùng đầu vào/đầu ra, tích hợp sẵn trình mô phỏng PLC và có thể dùng làm trình điều khiển chuẩn IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Thư viện giao thức PLC Omron: dùng FINS/TCP, FINS/UDP và HostLink để bao quát các dòng dùng cổng mạng và cổng nối tiếp, đọc/ghi vùng nhớ và giám sát thiết bị mà không phụ thuộc bên thứ ba. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Thư viện truyền thông PLC Mitsubishi: dùng FxLinks qua cổng nối tiếp cùng khung Ethernet MC, SLMP để bao quát các dòng FX, Q, iQ-R; thuần managed và không phụ thuộc thư viện bản quyền thương mại. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Trình điều khiển truyền thông PLC Schneider: dựa trên Modbus TCP để phân tích các địa chỉ gốc như %MW, %M, %I, %QW; che giấu chi tiết giao thức bằng đọc/ghi theo nhãn và tự động chuyển đổi kiểu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Trình điều khiển giao thức OPC UA và OPC DA: hợp nhất hai loại máy chủ OPC thành giao diện đọc/ghi điểm IoT, trả kết quả kèm mã chất lượng và dấu thời gian, hướng tới điều khiển quá trình và thu thập dữ liệu sản xuất. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Ngăn xếp giao thức điều khiển tòa nhà BACnet/IP: triển khai thuần managed việc phát hiện thiết bị, đọc/ghi thuộc tính, đăng ký thay đổi COV và xử lý cảnh báo; có cả client và máy chủ, có thể dùng làm trình điều khiển cho nền tảng IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Ngăn xếp đầy đủ cho máy chủ mạng và máy chủ ứng dụng LoRaWAN: triển khai thuần C#, kết nối gateway Semtech và hoàn tất nhập mạng OTAA/ABP, lập lịch đường xuống Class A/C cùng lưu trữ dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Nền tảng IoT nhẹ và gateway biên: phía thiết bị (southbound) dùng trình điều khiển NewLife.IoT để thu thập dữ liệu, phía nền tảng (northbound) báo cáo và gửi lệnh điều khiển qua HTTP/MQTT; có thể dùng làm bộ khung khởi đầu cho nền tảng tùy chỉnh. | — |
| **Telematics xe cộ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Toàn bộ chuỗi định vị và giám sát phương tiện JT/T 808: bao gồm ba phiên bản giao thức 2011/2013/2019 và hơn 70 thân thông điệp, kèm gateway TCP, quản trị Web và dịch vụ tiêu thụ dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Giao thức kết nối nền tảng tiêu chuẩn ngành JT/T 809: cung cấp client và máy chủ cho các nền tảng giám sát vận tải cấp trên và cấp dưới, hỗ trợ mã hóa đường truyền, bao gồm thông điệp nghiệp vụ của ba phiên bản 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Giao thức video trên xe JT/T 1078: phân tích RTP và đóng gói lại thành FLV/fMP4, cung cấp kết nối TCP/UDP, phát trực tiếp qua HTTP/WebSocket và phát lại bản ghi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Thành phần miền** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Thư viện tài liệu văn phòng mã nguồn mở cho .NET: đọc/ghi thống nhất các định dạng như Excel, Word, PPT, PDF mà không phụ thuộc bên ngoài; cung cấp ảnh chụp cấu trúc và bản vá theo điểm neo cho AI biên tập. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Thư viện xử lý âm thanh đa nền tảng cho .NET: ưu tiên thuần managed trong mã hóa/giải mã, DSP, tiền xử lý giọng nói và đọc/ghi container; chuỗi tín hiệu có thể kết hợp tự do. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Thư viện video .NET hướng tới giám sát IoT và truyền phát đa phương tiện thời gian thực: dùng API cấp khung hình để tổ chức mã hóa/giải mã, container và đẩy luồng, bao quát các tình huống video như ONVIF, GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Dùng một bộ giao diện IMap để hợp nhất các dịch vụ địa lý như Baidu, AMap, Tencent và Tianditu; tích hợp sẵn chuyển đổi tọa độ và cơ chế circuit breaker cho nhiều Key, doanh nghiệp đổi nhà cung cấp mà không cần sửa mã. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Thư viện tra cứu vị trí IPv4 cho phía máy chủ: ngoại tuyến dùng tìm kiếm nhị phân bằng ánh xạ bộ nhớ để tránh nạp toàn bộ bảng, trực tuyến là tùy chọn kèm cache, tệp dữ liệu tự động cập nhật. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Thư viện ngày lễ Trung Quốc ngoại tuyến cho chấm công, xếp ca và tính phí: tích hợp sẵn lịch nghỉ lễ và làm bù các năm, có thể suy ra các năm tương lai, kèm âm lịch và 24 tiết khí. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Công cụ & sản phẩm** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Hộp công cụ ngoại tuyến đa nền tảng cho nhà phát triển và vận hành: tích hợp các khả năng thông dụng như sinh mã nguồn, gỡ lỗi mạng và thiết bị công nghiệp, mã hóa/giải mã, regex và xử lý văn bản. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Thư viện kiểm soát thứ tự thực thi kiểm thử xUnit: hỗ trợ chạy theo thứ tự mã nguồn hoặc chỉ định độ ưu tiên bằng thuộc tính TestOrder, giúp các ca kiểm thử có phụ thuộc thứ tự chạy đúng như mong đợi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host máy chủ proxy: một tiến trình đồng thời chạy chuyển tiếp cổng NAT, proxy HTTP thuận và ngược; có thể cài thành dịch vụ hệ thống, hỗ trợ cập nhật nóng cấu hình và NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Nền tảng Git tự lưu trữ sẵn sàng dùng ngay: hỗ trợ kho công khai, kho riêng tư và phân quyền hai cấp nhóm/cá nhân, tích hợp sẵn duyệt mã, xem Blame và kiểm toán thao tác. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Trình cài đặt .NET runtime khởi chạy được từ host phiên bản thấp: tự động chọn phiên bản LTS/STS theo hệ thống và cài đặt im lặng, bao quát Windows cũ và Linux. | — |

> Huy hiệu lấy gói NuGet chính của từng dự án; OPC hiển thị song song hai gói UA và DA, còn các gói theme, gói mở rộng và gói vệ tinh khác xem trên trang NuGet tương ứng. Các thành phần khác không có trong bảng (tiện ích Office, các trình điều khiển giao thức và skin, v.v.) xem tại [tổ chức NewLifeX](https://github.com/NewLifeX) và [newlifex.com](https://newlifex.com).

## Nhóm

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Thành lập năm 2002, nhóm NewLife đã dành hơn hai thập kỷ cho hệ sinh thái .NET, IoT và AI, dẫn dắt gần 100 dự án mã nguồn mở (bản đồ hệ sinh thái gồm 48 dự án trụ cột) và theo đuổi phương châm “học vấn không phân thứ bậc — tinh thông ắt được tôn trọng”.

Các dự án mã nguồn mở bao quát các ngành điện lực, logistics và chuyển phát nhanh, y tế và sức khỏe, điện tử ô tô, điều khiển công nghiệp, giáo dục, thương mại điện tử xuyên biên giới, quản trị doanh nghiệp, internet, dữ liệu lớn và công nghệ thông tin nội địa; nhóm cung cấp giải pháp tích hợp phần cứng và phần mềm cho các ngành này.

Các thành phần mã nguồn mở đã được tải <!--nuget-total:start-->6.97M<!--nuget-total:end--> lần từ NuGet (toàn hệ sinh thái, tính đến 2026-12).

Website: https://newlifex.com · Tổ chức mã nguồn mở: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Tài khoản WeChat chính thức: 智能大石头 (quét mã để theo dõi)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Giấy phép

Dự án này được cấp phép theo [MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE); chứng chỉ strong-name `newlife.snk` được công bố để bạn có thể tự biên dịch và thay thế assembly, và mã nguồn có thể được sửa đổi, phân phối lại mà không cần ghi công.

> Nếu dự án này hữu ích với bạn, hãy tặng nó một Star, chia sẻ với đồng nghiệp hoặc góp ý cải tiến qua Issue/PR.
