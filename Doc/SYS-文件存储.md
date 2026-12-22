# 文件存储

魔方提供统一的文件存储服务，支持附件管理、本地存储和分布式文件同步。附件实体（Attachment）记录文件元数据，`SaveFile`/`SaveFiles` 方法处理上传流程，`CubeFileStorage` 实现多节点文件自动同步。

## Attachment 实体

`Attachment` 实体位于 `NewLife.Cube/Entity/附件.cs`，用于记录各系统模块使用的文件，支持 Local/NAS/OSS 等多种存储方式。

### 核心字段

| 字段 | 类型 | 说明 |
|------|------|------|
| `Id` | Int64 | 编号（时间戳类型，用于分布式唯一标识） |
| `Category` | String | 业务分类（如实体类型名：Order、User） |
| `Key` | String | 业务主键（如业务对象 ID） |
| `Title` | String | 标题（用于展示） |
| `FileName` | String | 原始文件名 |
| `Extension` | String | 文件扩展名（.pdf、.jpg 等） |
| `Size` | Int64 | 文件大小（字节） |
| `ContentType` | String | 内容类型（application/pdf 等） |
| `FilePath` | String | 相对路径或 OSS 路径 |
| `Hash` | String | 文件 MD5 哈希值 |
| `Source` | String | 源 URL（用于远程抓取） |
| `Url` | String | 访问 URL |
| `Downloads` | Int32 | 下载次数（累加字段） |
| `LastDownload` | DateTime | 最后下载时间 |

### 审计字段

实体集成了 `UserModule`、`TimeModule`、`IPModule`，自动记录：
- `CreateUserId` / `UpdateUserId`：创建者/更新者 ID
- `CreateTime` / `UpdateTime`：创建/更新时间
- `CreateIP` / `UpdateIP`：创建/更新 IP

### 索引

| 索引 | 字段 | 用途 |
|------|------|------|
| `IX_Attachment_Category_Key` | Category, Key | 按业务分类和业务键查询 |
| `IX_Attachment_FilePath` | FilePath | 按文件路径查询 |
| `IX_Attachment_Extension` | Extension | 按扩展名查询 |

### 查询方法

| 方法 | 签名 | 说明 |
|------|------|------|
| `FindById` | `Attachment FindById(Int64 id)` | 按 ID 查找（单对象缓存） |
| `FindAllByCategory` | `IList<Attachment> FindAllByCategory(String category)` | 按业务分类查找 |
| `FindAllByCategoryAndKey` | `IList<Attachment> FindAllByCategoryAndKey(String category, String key)` | 按分类和业务键查找 |
| `FindAllByExtension` | `IList<Attachment> FindAllByExtension(String extension)` | 按扩展名查找 |
| `GetCategoryList` | `IDictionary<String, String> GetCategoryList()` | 获取分类列表（字段缓存） |

```csharp
// 按分类查找
var list = Attachment.FindAllByCategory("avatar");

// 按分类和业务键查找
var list = Attachment.FindAllByCategoryAndKey("Order", orderId.ToString());

// 按扩展名查找
var pdfs = Attachment.FindAllByExtension(".pdf");
```

## 文件路径生成规则

`BuildFilePath` 方法按照标准规则生成文件存储路径：

```
{Category}\{yyyyMMdd}\{Id}{ext}
```

例如：`Order\20250115\1234567890.pdf`

```csharp
public String BuildFilePath(String path = null)
{
    var file = FilePath;
    if (FileName.IsNullOrEmpty() && !file.IsNullOrEmpty())
        FileName = Path.GetFileName(file);

    // 自动补充扩展名
    var ext = Extension;
    if (ext.IsNullOrEmpty() && !FileName.IsNullOrEmpty())
        ext = Path.GetExtension(FileName);
    Extension = ext;

    // 构造标准路径
    if (file.IsNullOrEmpty())
    {
        if (Id == 0 || Category.IsNullOrEmpty()) return null;
        var time = UploadTime;
        if (time.Year < 2000) time = DateTime.Today;
        FilePath = file = $"{Category}\\{time:yyyyMMdd}\\{Id}{ext}";
    }
    return file;
}
```

## 实体控制器文件上传

`EntityController<T>` 内置文件上传处理。控制器的 `SaveFiles` 方法自动遍历实体字段，识别附件字段并处理上传。

### SaveFiles 方法

```csharp
protected virtual async Task<IList<String>> SaveFiles(TEntity entity, String uploadPath = null)
{
    var fields = Factory.Fields;
    foreach (var fi in fields)
    {
        var dc = fi.Field;
        // 判断字段是否为附件字段
        if (dc.IsAttachment())
        {
            foreach (var file in Request.Form.Files)
            {
                if (file.Name.EqualIgnoreCase(fi.Name, fi.Name + "_attachment"))
                {
                    // 保存单个文件
                    var att = await SaveFile(entity, file, uploadPath, null);
                    if (att != null)
                    {
                        var url = ViewHelper.GetAttachmentUrl(att);
                        // 使用分号分隔多个文件 URL
                        entity.SetItem(fi.Name, list.Join(";"));
                    }
                }
            }
        }
    }
}
```

### SaveFile 方法

`SaveFile` 处理单个文件的完整上传流程：

```csharp
protected virtual async Task<Attachment> SaveFile(TEntity entity, IFormFile file,
    String uploadPath, String fileName)
{
    if (file == null) throw new ArgumentNullException(nameof(file));
    if (fileName.IsNullOrEmpty()) fileName = file.FileName;

    using var span = DefaultTracer.Instance?.NewSpan(nameof(SaveFile),
        new { name = file.Name, fileName, uploadPath });

    // 1. 构建附件对象
    var id = Factory.Unique != null ? entity[Factory.Unique] : null;
    var att = new Attachment
    {
        Category = typeof(TEntity).Name,   // 实体类型名作为分类
        Key = id + "",                      // 业务主键
        Title = entity + "",               // 实体标题
        FileName = fileName,
        Extension = Path.GetExtension(fileName),
        ContentType = GetContentType(fileName)
    };

    // 2. 保存文件到存储
    var rs = await att.SaveFile(file.OpenReadStream(), uploadPath, fileName);

    // 3. 设置文件路径和大小
    if (rs)
    {
        att.FilePath = att.BuildFilePath();
        att.Size = file.Length;
    }

    // 4. 保存附件记录到数据库
    att.Insert();

    // 5. 审计日志
    var log = LogProvider.Provider.CreateLog(type, "上传", rs,
        $"上传 {file.FileName} ，目录 {uploadPath} ，保存为 {att.FilePath}",
        0, null, UserHost);

    return att;
}
```

### 在实体控制器中使用

```csharp
protected override Int32 OnInsert(Order entity)
{
    // 自动保存上传文件到实体附件字段
    SaveFiles(entity);
    return base.OnInsert(entity);
}
```

## 文件下载接口

`CubeController.File` 提供统一的文件下载接口，路径为 `/cube/file?id={Id}`。

```csharp
[HttpGet]
public async Task<ActionResult> File(String id)
{
    if (id.IsNullOrEmpty()) return NotFound("非法附件编号");

    // 去掉装饰性后缀（如 123.pdf 中的 .pdf）
    var p = id.IndexOf('.');
    if (p > 0) id = id[..p];

    // 查询附件记录
    var att = Attachment.FindById(id.ToLong());
    if (att == null) return NotFound("找不到附件信息");

    // 统计下载次数（异步保存，5秒内合并更新）
    att.Downloads++;
    att.LastDownload = DateTime.Now;
    att.SaveAsync(5_000);

    // 若本地文件不存在，尝试远程抓取
    var filePath = att.GetFilePath();
    if (filePath.IsNullOrEmpty() || !System.IO.File.Exists(filePath))
    {
        var url = att.Source;
        if (url.IsNullOrEmpty()) return NotFound("找不到附件文件");

        var rs = await att.Fetch(url);
        if (!rs) return NotFound("附件远程抓取失败");
        filePath = att.GetFilePath();
    }

    // 返回文件
    if (!filePath.IsNullOrEmpty() && System.IO.File.Exists(filePath))
        return PhysicalFile(filePath, att.ContentType, att.FileName);
    else
        return NotFound("附件文件不存在");
}
```

### 下载 URL 格式

| URL 格式 | 说明 |
|----------|------|
| `/cube/file?id=1234567890` | 标准下载链接 |
| `/cube/file?id=1234567890.pdf` | 带扩展名的友好链接（扩展名被自动忽略） |

### 下载流程

1. 解析附件 ID（去掉装饰性扩展名后缀）
2. 从数据库查询 `Attachment` 记录
3. 累加下载次数，使用 `SaveAsync(5_000)` 异步合并保存
4. 定位本地文件，若不存在则触发远程抓取
5. 返回物理文件响应（带正确的 ContentType 和原始文件名）

## 配置参数

| 配置项 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `UploadPath` | String | `Uploads` | 文件上传根目录（相对路径） |
| `FileStorageProvide` | Boolean | true | 是否响应其他节点的文件下载请求（P2P 同步） |
| `FileStorageFetch` | Boolean | true | 是否主动拉取其他节点发布的新文件 |
| `FileStorageFetchTimeout` | Int32 | 5000 | 文件存储拉取超时（毫秒）。下载本地缺失文件时等待其他节点同步的最大时间 |
| `AttachmentStorage` | String | `Local` | 附件存储类型。Local本地磁盘，Oss阿里云，Cos腾讯云，Qiniu七牛，EasyIO |
| `ObjectStorageServer` | String | "" | 对象存储服务器。OSS/COS/七牛S3兼容端点 |
| `ObjectStorageBucket` | String | "" | 对象存储桶 |
| `ObjectStoragePrefix` | String | "" | 对象存储目录前缀。桶内目录，如 idp/test/windows/important；为空放在桶根 |
| `ObjectStorageRegion` | String | `cn-north-1` | 对象存储区域。用于S3签名作用域 |
| `ObjectStorageAppId` | String | "" | 对象存储应用标识。AccessKeyId |
| `ObjectStorageSecret` | String | "" | 对象存储应用密钥。AccessKeySecret |

### appsettings.json 配置示例

```json
{
  "CubeSetting": {
    "UploadPath": "Uploads",
    "FileStorageProvide": true,
    "FileStorageFetch": true
  }
}
```

## 分布式文件存储

`CubeFileStorage` 基于星尘（Stardust）的分布式文件存储框架，实现多节点之间自动文件同步。

### 注册服务

```csharp
services.AddCubeFileStorage("MyApp");
```

### 工作原理

`CubeFileStorage` 继承 `DefaultFileStorage`，以 `Attachment` 表作为文件元数据源：

```csharp
public class CubeFileStorage : DefaultFileStorage
{
    public CubeFileStorage(CubeSetting setting, IServiceProvider serviceProvider,
        ITracer tracer, ILog log)
    {
        RootPath = setting.UploadPath;           // 根路径
        DownloadUri = "/cube/file?id={Id}";      // 下载 URL 格式
    }
}
```

> 事件总线由基类 `DefaultFileStorage` 自动初始化（DI `IEventBusFactory` 统一通道降级：Redis 队列 → 星尘 WebSocket → 内存缓存），无需子类覆写。

### 核心功能

| 功能 | 方法 | 说明 |
|------|------|------|
| 获取文件元数据 | `GetLocalFileMeta` | 从 Attachment 表读取文件信息 |
| 扫描缺失文件 | `GetMissingAttachments` | 遍历 Attachment 表，找出本地不存在的文件 |
| 文件同步 | 自动 | 从其他节点拉取缺失文件到本地 |

### 扫描缺失文件

`GetMissingAttachments` 分页遍历附件表，检查每条记录对应的本地文件是否存在：

```csharp
protected override IEnumerable<IFileInfo> GetMissingAttachments(DateTime startTime)
{
    var exp = new WhereExpression();
    if (startTime.Year > 2000) exp &= Attachment._.CreateTime >= startTime;

    while (true)
    {
        var list = Attachment.FindAll(exp, page);
        if (list == null || list.Count == 0) break;

        foreach (var att in list)
        {
            var filePath = att.GetFilePath(RootPath);
            if (!filePath.IsNullOrEmpty() && !System.IO.File.Exists(filePath))
            {
                yield return new NewFileInfo
                {
                    Id = att.Id,
                    Name = att.FileName,
                    Path = att.FilePath,
                    Hash = att.Hash,
                    Length = att.Size,
                };
            }
        }

        if (list.Count < page.PageSize) break;
        page.PageIndex++;
    }
}
```

### 分布式同步流程

```
节点A上传文件 → 保存到本地磁盘 → 写入 Attachment 表
                                       ↓
节点B启动 → 扫描 Attachment 表 → 发现缺失文件
                                       ↓
节点B ← 从节点A拉取文件 ← 通过 DownloadUri 下载
                ↓
节点B保存本地副本 → 后续请求直接返回本地文件
```

## 云存储（OSS/COS/七牛）

除本地磁盘与P2P分布式同步外，魔方附件支持切换为对象存储（阿里云OSS、腾讯云COS、七牛Kodo），解决分布式部署下附件共用问题，无需每个节点保留完整副本。

### 存储抽象

附件读写通过 `IAttachmentStorage` 抽象，默认实现 `LocalAttachmentStorage`（本地磁盘），云存储使用 `ObjectAttachmentStorage` 包装 `IObjectStorage`：

```
IAttachmentStorage
 ├─ LocalAttachmentStorage      # 本地磁盘（默认）
 └─ ObjectAttachmentStorage     # 包装 IObjectStorage
      ├─ S3ObjectStorage        # S3兼容协议，对接OSS/COS/七牛
      └─ EasyClient             # 对接EasyIO（核心库自带）
```

- `AttachmentProvider` 为静态门面，`Attachment.SaveFile/Fetch/GetFilePath` 与 `CubeController` 下载统一经由它读写
- `Attachment` 实体新增 `Storage` 字段记录存储类型（Local/Oss/Cos/Qiniu/EasyIO），历史附件未记录时按本地处理
- 云存储启用时 `CubeFileStorage` 的P2P缺失扫描自动跳过云附件，避免误判

### 配置

在 `CubeSetting`（系统功能）配置附件存储类型与对象存储三元组：

```json
{
  "CubeSetting": {
    "AttachmentStorage": "Oss",
    "ObjectStorageServer": "oss-cn-beijing.aliyuncs.com",
    "ObjectStorageBucket": "mybucket",
    "ObjectStoragePrefix": "idp/test/windows/important",
    "ObjectStorageRegion": "cn-beijing",
    "ObjectStorageAppId": "AccessKeyId",
    "ObjectStorageSecret": "AccessKeySecret"
  }
}
```

| 厂商 | Server | Bucket | Region |
|------|--------|--------|--------|
| 阿里云OSS | oss-cn-beijing.aliyuncs.com | mybucket | cn-beijing |
| 腾讯云COS | cos.ap-beijing.myqcloud.com | mybucket-1250000000 | ap-beijing |
| 七牛Kodo | s3-cn-east-1.qiniucs.com | mybucket | cn-east-1 |

`S3ObjectStorage` 基于AWS SigV4签名、路径风格访问，流式上传（UNSIGNED-PAYLOAD），无需引入厂商SDK。

### 读写流程

```
上传：SaveFile → AttachmentProvider → ObjectAttachmentStorage → S3 PutObject → 记录 Storage/Size/Hash
下载：/cube/file?id=xxx → 云附件 → GetUrl（预签名Url）→ Redirect
删除：OnDelete → DeleteFileAsync → S3 DeleteObject
```

- 云附件下载返回预签名Url（默认3600秒有效期），保留 `CheckAttachmentAccess` 细粒度权限校验
- 上传时单遍计算MD5哈希与大小，写入 `Hash`/`Size` 字段
- 附件管理界面显示存储类型与云地址，支持按存储类型筛选

## 管理后台

附件管理在管理后台 **魔方管理 → 附件** 中可查看和管理。

支持的操作：
- **列表查看**：按分类、扩展名筛选附件
- **详情查看**：查看文件元数据、下载次数等
- **文件下载**：直接下载附件文件
- **删除管理**：删除附件记录和文件

## 最佳实践

1. **分类命名**：使用实体类型名作为 `Category`，便于按业务模块管理文件
2. **路径规划**：利用默认的 `{Category}\{yyyyMMdd}\{Id}{ext}` 路径格式，避免目录文件过多
3. **多节点部署**：启用 `FileStorageProvide` 和 `FileStorageFetch` 实现文件自动同步
4. **NAS 共享**：如果使用共享存储（NAS），可不启用分布式同步，直接配置 `UploadPath` 到共享目录
5. **哈希校验**：利用 `Hash` 字段进行文件去重和完整性校验
6. **定期清理**：利用内置 `AttachmentCleanJob` 定时作业，定期清理长期没有下载的附件（管理后台 **系统管理 → 定时作业** 启用，可配置无下载天数、下载次数阈值等参数，参见 [定时作业](SYS-定时作业.md)）

## 管理后台

附件在管理后台 **系统管理 → 附件管理** 中查看：
- 查看所有上传文件
- 按分类、业务键筛选
- 下载和预览文件
- 删除过期文件
