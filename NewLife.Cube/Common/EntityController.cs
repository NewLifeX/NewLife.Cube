using System.ComponentModel;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Attributes;
using NewLife.Cube.Extensions;
using NewLife.Cube.ViewModels;
using NewLife.Data;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Remoting;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>实体控制器基类</summary>
public partial class EntityController<TEntity, TModel>
{
    #region 默认Action
    /// <summary>批量删除主键上限。超过时应改用条件删除</summary>
    public const Int32 MaxBatchDelete = 100;

    /// <summary>删除数据。主键在路径中</summary>
    /// <param name="id">主键</param>
    /// <returns>删除结果响应，失败时携带错误码与消息</returns>
    [EntityAuthorize(PermissionFlags.Delete)]
    [DisplayName("Delete {type}")]
    [HttpDelete("/api/[area]/[controller]/{id}")]
    public virtual ApiResponse<ApiRow> Delete(String id)
    {
        if (id.IsNullOrEmpty()) throw new ApiException(Models.CubeCode.ParamError.ToInt(), L.T("Missing primary key."));

        var act = L.T("Delete");

        // 记录不存在返回 404：XCode 的 FindByKeyForEdit 会抛 XException（被统一映射成 500），
        // 这里捕获后改返回 404。不能先用 Factory.FindByKey 判存——默认查询会过滤假删除行，
        // 导致“第二次删除执行物理删除 / restore 恢复”的分支永远走不到
        TEntity entity;
        try
        {
            entity = FindData(id);
        }
        catch (XException)
        {
            throw new ApiException(ApiCode.NotFound.ToInt(), L.T("The requested data [{0}] does not exist.", id));
        }

        if (entity == null || (entity as IEntity).IsNullKey) throw new ApiException(ApiCode.NotFound.ToInt(), L.T("The requested data [{0}] does not exist.", id));

        try
        {
            act = ProcessDelete(entity);
            return new ApiResponse<ApiRow> { Code = 0, Message = L.T("{0} succeeded!", act), Data = OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)) };
        }
        catch (Exception ex)
        {
            return BuildFailResponse(ex, act, OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)));
        }
    }

    /// <summary>批量或按条件删除。ids 传选中主键（逗号分隔或重复参数，最多 <see cref="MaxBatchDelete"/> 个）；未传 ids 时按当前搜索条件删除全部匹配行</summary>
    /// <param name="ids">主键集合</param>
    /// <returns>删除结果响应；Data 为受影响行数说明，失败时携带错误码与消息</returns>
    [EntityAuthorize(PermissionFlags.Delete)]
    [DisplayName("Delete {type} in bulk")]
    [HttpDelete("/api/[area]/[controller]")]
    public virtual ApiResponse<String> DeleteAll([FromQuery] String[] ids = null)
    {
        var act = L.T("Delete");
        try
        {
            var n = 0;
            if (Request.Query.ContainsKey("ids"))
            {
                var keys = (ids ?? []).SelectMany(e => e.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToArray();
                if (keys.Length == 0) throw new ApiException(Models.CubeCode.ParamError.ToInt(), L.T("No data specified for deletion."));
                if (keys.Length > MaxBatchDelete) throw new ApiException(Models.CubeCode.ParamError.ToInt(), L.T("Too many ids to delete at once. Use query conditions instead."));

                foreach (var item in keys)
                {
                    var entity = FindData(item);
                    if (entity == null) continue;

                    ProcessDelete(entity);
                    n++;
                }
            }
            else
            {
                var p = new Pager(WebHelper.Params) { PageSize = 0 };// 删除全部匹配行，不受分页限制
                // 排除分页系统参数后若无业务搜索条件，拒绝删除
                var sys = new[] { "pageIndex", "pageSize", "sort", "desc", "ids" };
                if (!p.Params.Keys.Any(e => !e.EqualIgnoreCase(sys)))
                    throw new ApiException(Models.CubeCode.ParamError.ToInt(), L.T("No delete condition specified; refusing to delete all data."));

                foreach (var entity in SearchData(p).ToList())
                {
                    ProcessDelete(entity);
                    n++;
                }
            }

            return new ApiResponse<String> { Code = 0, Message = L.T("{0} succeeded! Total {1} rows", act, n), Data = n.ToString() };
        }
        catch (Exception ex)
        {
            // 返回 ApiResponse<String>，复用 BuildFailResponse 后做类型适配（保留错误码/消息/字段错误）
            var fail = BuildFailResponse<ApiRow>(ex, act, null);
            return new ApiResponse<String> { Code = fail.Code, Message = fail.Message, Data = null, FieldErrors = fail.FieldErrors };
        }
    }

    /// <summary>添加数据</summary>
    /// <param name="model">提交的模型数据，字段与实体属性对应</param>
    /// <returns>新增后的实体响应，校验失败时携带字段错误</returns>
    [DisplayName("Add {type}")]
    [EntityAuthorize(PermissionFlags.Insert)]
    [HttpPost("/api/[area]/[controller]")]
    public virtual async Task<ApiResponse<ApiRow>> Insert(TModel model)
    {
        // 实例化实体对象，然后拷贝
        if (model is TEntity entity) return await ProcessInsert(entity);

        // 纯实例化，不执行创建过滤器；缺失的归属字段由 Insert 校验阶段按上下文补齐
        entity = Factory.Create(false) as TEntity;

        try
        {
            // 只覆盖请求 JSON 中实际出现的字段，未提交字段保持实体默认值，避免模型默认值冲掉服务端默认值
            var fields = await GetSubmittedFieldsAsync();
            if (fields != null)
                CopySubmitted(entity, model, fields, Factory.Unique?.Name);
            else if (model is IModel src)
                entity.CopyFrom(src, true, true);
            else
                entity.Copy(model);
        }
        catch (Exception ex)
        {
            return BuildFailResponse(ex, L.T("Add"), OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)));
        }

        return await ProcessInsert(entity);
    }

    /// <summary>添加数据</summary>
    /// <param name="entity">已通过校验、待写入数据库的实体</param>
    /// <returns>新增结果响应</returns>
    [NonAction]
    protected virtual async Task<ApiResponse<ApiRow>> ProcessInsert(TEntity entity)
    {
        // 检测避免乱用Add/id
        if (Factory.Unique.IsIdentity && entity[Factory.Unique.Name].ToInt() != 0)
            throw new Exception(L.T("Adding data must not include a route id."));

        try
        {
            if (!Valid(entity, DataObjectMethodType.Insert, true))
                throw new Exception(L.T("Validation failed."));

            // 基于 Model.xml 元数据的字段级校验（必填、长度等），提前发现问题返回明确错误
            // 默认关闭（EntityController2.EnableFieldValidation => false）；子类重写为 true 开启
            if (EnableFieldValidation)
            {
                var fieldErrors = ValidateEntityFields(entity, DataObjectMethodType.Insert);
                if (fieldErrors != null)
                {
                    var firstMsg = fieldErrors[0].Message;
                    WriteLog("Add", false, firstMsg);
                    return new ApiResponse<ApiRow>
                    {
                        Code = Models.CubeCode.ParamError.ToInt(),
                        Message = SysConfig.Develop ? $"{L.T("Add failed!")} {firstMsg}" : L.T("Add failed!"),
                        Data = OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)),
                        FieldErrors = fieldErrors
                    };
                }
            }

            OnInsert(entity);

            // 先插入再保存附件，主要是为了在附件表关联业务对象主键
            var fs = await SaveFiles(entity);
            // 将通过独立上传得到的临时附件绑定到已新建主记录
            await BindAttachments(entity);
            if (fs.Count > 0) OnUpdate(entity);

            if (LogOnChange) LogProvider.Provider.WriteLog("Insert", entity);

            return new ApiResponse<ApiRow> { Code = 0, Message = L.T("Add succeeded!"), Data = OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)) };
        }
        catch (Exception ex)
        {
            // 添加失败，Id清零，否则会显示保存按钮
            entity[Factory.Unique.Name] = 0;

            return BuildFailResponse(ex, L.T("Add"), OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)));
        }
    }

    /// <summary>更新数据。主键在路径中</summary>
    /// <remarks>
    /// 语义为"部分更新"：先按主键查出库中记录，再只覆盖本次请求实际提交的字段。
    /// 提交范围优先取请求 JSON 的顶层字段名，非 JSON 请求退回实体脏字段标记。
    /// 未提交的字段保持数据库原值，显式提交 null 则清空该字段。
    /// </remarks>
    /// <param name="id">主键</param>
    /// <param name="model">提交的模型</param>
    /// <returns>更新后的实体响应；未提交字段保持原值</returns>
    [EntityAuthorize(PermissionFlags.Update)]
    [DisplayName("Update {type}")]
    [HttpPut("/api/[area]/[controller]/{id}")]
    public virtual async Task<ApiResponse<ApiRow>> Update(String id, TModel model)
    {
        if (id.IsNullOrEmpty()) throw new ApiException(Models.CubeCode.ParamError.ToInt(), L.T("Missing primary key."));

        var uk = Factory.Unique;
        // 路径与请求体都带主键时必须一致，避免"路径指向 A、内容改 B"。
        // 注意用属性反射取值：XCode 实体索引器只读扩展字典，属性赋过的值取不到
        var pi = typeof(TModel).GetPropertyEx(uk.Name, true);
        var current = ((pi != null && pi.CanRead ? pi.GetValue(model) : model.GetValue(uk.Name)) + "").Trim();
        if (!current.IsNullOrEmpty() && current != "0" && current != id)
            throw new ApiException(Models.CubeCode.ParamError.ToInt(), L.T("The primary key in the route does not match the one in the request body."));

        var key = id.ChangeType(uk.Type);

        // 先查出来，再按提交范围覆盖，避免"未提交字段被默认值清空"
        var entity = FindData(key);
        if (entity == null || (entity as IEntity).IsNullKey)
            throw new XException("The requested data [{0}] does not exist.", key);

        try
        {
            // 优先用请求 JSON 的顶层字段名确定"提交范围"，能区分"未提交"与"显式 null"；
            // 非 JSON 请求（如程序内调用）退回实体脏字段标记
            var fields = await GetSubmittedFieldsAsync();
            if (fields != null)
                CopySubmitted(entity, model, fields, uk.Name);
            else if (model is TEntity submitted)
                MergeSubmitted(entity, submitted);
            else
                entity.Copy(model, false, uk.Name);
        }
        catch (Exception ex)
        {
            return BuildFailResponse(ex, L.T("Save"), OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)));
        }

        return await ProcessUpdate(entity);
    }

    /// <summary>把提交实体中实际赋值过的字段覆盖到库中实体</summary>
    /// <param name="target">库中实体</param>
    /// <param name="source">请求绑定的实体</param>
    protected void MergeSubmitted(TEntity target, TEntity source)
    {
        var uk = Factory.Unique;
        var type = typeof(TEntity);
        var dirtys = ((IEntity)source).Dirtys;
        foreach (var fi in Factory.Fields)
        {
            if (fi.Name.EqualIgnoreCase(uk.Name)) continue;
            if (!dirtys[fi.Name]) continue;

            var pi = type.GetPropertyEx(fi.Name, true);
            if (pi == null || !pi.CanRead || !pi.CanWrite) continue;

            // 只写字段留空表示不修改：编辑表单不回填密码，原样提交会把库中密码清空
            if (IsWriteOnlyName(fi.Name) && IsEmpty(pi.GetValue(source))) continue;

            pi.SetValue(target, pi.GetValue(source));
        }
    }

    /// <summary>把模型中被请求 JSON 命中的字段覆盖到库中实体</summary>
    /// <param name="target">库中实体</param>
    /// <param name="model">请求绑定的模型</param>
    /// <param name="fields">请求 JSON 的顶层字段名</param>
    /// <param name="keyName">主键名，跳过不覆盖</param>
    protected void CopySubmitted(TEntity target, TModel model, ISet<String> fields, String keyName)
    {
        var targetType = typeof(TEntity);
        var modelType = model.GetType();
        foreach (var fi in Factory.Fields)
        {
            if (fi.Name.EqualIgnoreCase(keyName)) continue;
            if (!fields.Contains(fi.Name)) continue;

            var tpi = targetType.GetPropertyEx(fi.Name, true);
            var spi = modelType.GetPropertyEx(fi.Name, true);
            if (tpi == null || !tpi.CanWrite || spi == null || !spi.CanRead) continue;

            // 只写字段留空表示不修改：编辑表单不回填密码，原样提交会把库中密码清空
            if (IsWriteOnlyName(fi.Name) && IsEmpty(spi.GetValue(model))) continue;

            tpi.SetValue(target, spi.GetValue(model));
        }
    }

    /// <summary>读取请求体中实际提交的顶层字段名。未启用缓冲或非 JSON 对象时返回 null</summary>
    /// <returns>请求体中实际出现的顶层字段名集合；无法读取请求体时返回 null</returns>
    protected async Task<ISet<String>> GetSubmittedFieldsAsync()
    {
        var body = Request.Body;
        if (body == null || !body.CanSeek) return null;

        var position = body.Position;
        try
        {
            body.Position = 0;
            using var doc = await JsonDocument.ParseAsync(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;

            var set = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in doc.RootElement.EnumerateObject()) set.Add(item.Name);

            return set;
        }
        catch
        {
            return null;
        }
        finally
        {
            body.Position = position;
        }
    }

    /// <summary>更新数据</summary>
    /// <param name="entity">已完成字段合并、待更新的实体</param>
    /// <returns>更新结果响应</returns>
    [NonAction]
    protected virtual async Task<ApiResponse<ApiRow>> ProcessUpdate(TEntity entity)
    {
        try
        {
            if (!Valid(entity, DataObjectMethodType.Update, true))
                throw new Exception(L.T("Validation failed."));

            // 基于 Model.xml 元数据的字段级校验（必填、长度等），提前发现问题返回明确错误
            // 默认关闭（EntityController2.EnableFieldValidation => false）；子类重写为 true 开启
            if (EnableFieldValidation)
            {
                var fieldErrors = ValidateEntityFields(entity, DataObjectMethodType.Update);
                if (fieldErrors != null)
                {
                    var firstMsg = fieldErrors[0].Message;
                    WriteLog("Edit", false, firstMsg);
                    return new ApiResponse<ApiRow>
                    {
                        Code = Models.CubeCode.ParamError.ToInt(),
                        Message = SysConfig.Develop ? $"{L.T("Save failed!")} {firstMsg}" : L.T("Save failed!"),
                        Data = null,
                        FieldErrors = fieldErrors
                    };
                }
            }

            await SaveFiles(entity);
            // 将通过独立上传得到的新附件绑定到主记录
            await BindAttachments(entity);

            OnUpdate(entity);

            return new ApiResponse<ApiRow> { Code = 0, Message = L.T("Save succeeded!"), Data = OnProject(entity, OnGetOutputFields(ViewKinds.EditForm, entity)) };
        }
        catch (Exception ex)
        {
            // 保留 ModelState 以兼容 MVC 视图场景
            ModelState.AddModelError((ex as ArgumentException)?.ParamName ?? "", ex.Message);

            return BuildFailResponse<ApiRow>(ex, L.T("Save"), null);
        }
    }
    #endregion

    #region 辅助方法
    /// <summary>基于实体字段元数据（Model.xml）校验必填、长度等约束，返回字段级错误列表</summary>
    /// <param name="entity">待校验的实体对象</param>
    /// <param name="type">操作类型（Insert使用AddFormFields，Update使用EditFormFields）</param>
    /// <returns>字段错误列表，无错误时返回null</returns>
    private static List<FieldError> ValidateEntityFields(TEntity entity, DataObjectMethodType type)
    {
        var fields = type == DataObjectMethodType.Insert ? AddFormFields : EditFormFields;
        var errors = new List<FieldError>();

        foreach (var df in fields)
        {
            // 跳过主键和只读字段
            if (df.PrimaryKey || df.ReadOnly) continue;

            var value = entity[df.Name];
            var displayName = df.DisplayName ?? df.Name;

            // 1. 必填校验：数据库列定义为 NOT NULL 的字段
            if (!df.Nullable)
            {
                if (value == null || (value is String s && s.IsNullOrEmpty()))
                {
                    errors.Add(new FieldError
                    {
                        Field = df.Name,
                        Message = L.T("{0} is required.", displayName)
                    });
                    continue; // 必填不通过则跳过后续长度检查
                }
            }

            // 2. 字符串长度校验
            if (df.Length > 0 && value is String str && str.Length > df.Length)
            {
                errors.Add(new FieldError
                {
                    Field = df.Name,
                    Message = L.T("{0} must not exceed {1} characters.", displayName, df.Length)
                });
            }
        }

        return errors.Count > 0 ? errors : null;
    }
    #endregion

    #region 导入Excel/Csv/Json/Zip
    /// <summary>导入文件（Excel/Csv/Json/Zip），然后批量写入数据库。路由为 POST /api/{area}/{controller}/import</summary>
    /// <param name="file">上传的 Excel/Csv/Json/Zip 文件</param>
    /// <returns>统一 Json 响应，message 含导入行数</returns>
    /// <remarks>依据文件扩展名分发到 ImportExcel/ImportCsv/ImportJson/ImportZip；导入失败时返回 code!=0 的业务错误</remarks>
    [HttpPost("/api/[area]/[controller]/import")]
    [EntityAuthorize(PermissionFlags.Insert)]
    [DisplayName("Import Excel/Csv/Json/Zip")]
    [Idempotent]
    public virtual IActionResult Import(IFormFile file)
    {
        if (file == null || file.Length <= 0) throw new ArgumentNullException(nameof(file), L.T("No file was uploaded."));

        // 体积上限：防止超大文件导入耗尽内存（0 表示不限制）
        var maxMb = CubeSetting.Current.UploadMaxSize;
        if (maxMb > 0 && file.Length > maxMb * 1024L * 1024L)
            return Json(Models.CubeCode.ParamError.ToInt(), L.T("The file size must not exceed {0} MB.", maxMb));

        WriteLog(nameof(Import), true, L.T("Start importing file [{0}], size [{1:n0}] bytes, type [{2}].", file.FileName, file.Length, file.ContentType));

        var factory = Factory;
        var page = GetCachePager();
        using var stream = file.OpenReadStream();
        var name = file.FileName;
        var ext = Path.GetExtension(file.FileName).ToLower();
        LastImportReport = null;
        Int32 rs;
        try
        {
            rs = ext switch
            {
                ".xls" or ".xlsx" => ImportExcel(name, stream, factory, page),
                ".csv" => ImportCsv(name, stream, factory, page),
                ".json" => ImportJson(name, stream, factory, page),
                ".zip" => ImportZip(name, stream, factory, page),
                _ => throw new NotSupportedException(L.T("Unsupported import file type [{0}].", ext)),
            };
        }
        catch (Exception ex) when (ex is not ApiException and not NoPermissionException)
        {
            // 文件类型不识别、内容解析失败等属于客户端问题：返回 -2，避免当服务端故障，也不把解析细节抛给前端
            var detail = ex.GetTrue().Message;
            WriteLog(nameof(Import), false, L.T("Failed to import file [{0}]: {1}", name, detail));
            throw new ApiException(Models.CubeCode.ParamError.ToInt(), L.T("Failed to parse the import file. Check the file format and column types."));
        }

        var report = LastImportReport;
        var msg = rs == 0 && report != null
            ? report.Unchanged > 0 && report.Unchanged == report.Total
                ? L.T("Read {1} data rows from [{0}]. Existing records are unchanged.", name, report.Total)
                : L.T("Read {1} data rows from [{0}]. No records were written.", name, report.Total)
            : L.T("Imported [{0}], {1} rows.", name, rs);
        WriteLog(nameof(Import), true, msg);

        return Json(0, msg, report);
    }
    #endregion
}
