using System.ComponentModel;
using System.IO.Compression;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using NewLife.Collections;
using NewLife.Cube.Attributes;
using NewLife.Cube.Entity;
using NewLife.Cube.Models;
using NewLife.Cube.ViewModels;
using NewLife.IO;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Remoting;
using NewLife.Serialization;
using NewLife.Web;
using Stardust.Storages;
using XCode;
using XCode.Configuration;
using XCode.Membership;
using XCode.Model;

namespace NewLife.Cube;

/// <summary>实体控制器基类</summary>
/// <typeparam name="TEntity"></typeparam>
public class EntityController<TEntity> : EntityController<TEntity, TEntity> where TEntity : Entity<TEntity>, new() { }

/// <summary>实体控制器基类</summary>
/// <typeparam name="TEntity"></typeparam>
/// <typeparam name="TModel"></typeparam>
public partial class EntityController<TEntity, TModel> : ReadOnlyEntityController<TEntity> where TEntity : Entity<TEntity>, new()
{
    #region 构造
    /// <summary>实例化</summary>
    public EntityController() => PageSetting.IsReadOnly = false;

    /// <summary>是否启用基于 Model.xml 元数据的自动字段校验（必填、长度等）。默认 true。子类可 override 返回 false 关闭</summary>
    protected virtual Boolean EnableFieldValidation => false;
    #endregion

    #region 导入报告
    /// <summary>最近一次导入的详细报告。由导入方法填充，供 Import 动作返回给前端</summary>
    protected ImportReport LastImportReport { get; set; }

    /// <summary>获取或创建导入报告。Zip 递归导入时共用同一份报告</summary>
    /// <returns></returns>
    protected ImportReport GetImportReport() => LastImportReport ??= new ImportReport();

    /// <summary>保存一批数据，失败时记录批次级错误而不中断整个导入</summary>
    /// <param name="factory">实体工厂</param>
    /// <param name="list">待保存实体集合，保存后会被清空</param>
    /// <param name="context">导入上下文</param>
    /// <param name="report">导入报告</param>
    /// <returns>成功保存的行数</returns>
    protected virtual Int32 SaveImportBatch(IEntityFactory factory, IList<IEntity> list, ImportContext context, ImportReport report)
    {
        if (list == null || list.Count == 0) return 0;

        try
        {
            using var trans = factory.Session.CreateTrans();
            context.Unchanged = 0;
            var rs = OnImport(factory, list, context);
            trans.Commit();
            report.Success += rs;
            report.Unchanged += context.Unchanged;
            return rs;
        }
        catch (Exception ex) when (ex is not ApiException and not NoPermissionException)
        {
            WriteLog(L.T("Import batch"), false, ex.GetTrue().Message);
            report.AddError(0, L.T("Could not save this batch. Check that the data satisfies the import requirements or contact support."), context.Sheet ?? context.Name, null, list.Count);
            return 0;
        }
        finally
        {
            list.Clear();
        }
    }
    #endregion

    #region 默认Action
    private String ProcessDelete(TEntity entity)
    {
        // 假删除与恢复。首次删除标记假删除，假删除后再删除则是真正删除
        var act = L.T("Delete");
        var fi = GetDeleteField();
        if (fi != null)
        {
            var restore = GetRequest("restore").ToBoolean();
            // 首次假删除
            if (!entity[fi.Name].ToBoolean())
            {
                entity.SetItem(fi.Name, true);

                if (!Valid(entity, DataObjectMethodType.Update, true))
                    throw new Exception(L.T("Validation failed."));

                OnUpdate(entity);
            }
            // 假删除时第二次提交，则执行恢复，或者没有启用二次删除
            else if (restore || !PageSetting.DoubleDelete)
            {
                entity.SetItem(fi.Name, !restore);
                if (restore) act = L.T("Restore");

                if (!Valid(entity, DataObjectMethodType.Update, true))
                    throw new Exception(L.T("Validation failed."));

                OnUpdate(entity);
            }
            // 假删除时第二次删除，则执行真正删除
            else
            {
                if (!Valid(entity, DataObjectMethodType.Delete, true))
                    throw new Exception(L.T("Validation failed."));

                OnDelete(entity);
            }
        }
        else
        {
            if (!Valid(entity, DataObjectMethodType.Delete, true))
                throw new Exception(L.T("Validation failed."));

            OnDelete(entity);
        }

        return act;
    }

    private static FieldItem GetDeleteField() => Factory.Fields.FirstOrDefault(e => e.Name.EqualIgnoreCase("Deleted", "IsDelete", "IsDeleted") && e.Type == typeof(Boolean));

    /// <summary>批量启用。主键集合放在请求的 keys 参数（查询串、表单或 JSON 体均可）</summary>
    /// <param name="reason">操作原因，写入操作日志</param>
    /// <returns>实际改动的行数</returns>
    /// <remarks>对齐 MVC 的 EnableSelect 动作：实体必须含 Boolean 类型 Enable 字段，权限要求为修改。</remarks>
    [EntityAuthorize(PermissionFlags.Update)]
    [DisplayName("Batch enable")]
    [HttpPost("/api/[area]/[controller]/enableSelect")]
    public virtual ApiResponse<Int32> EnableSelect(String reason = null) => SetEnableSelect(true, reason);

    /// <summary>批量禁用。主键集合放在请求的 keys 参数（查询串、表单或 JSON 体均可）</summary>
    /// <param name="reason">操作原因，写入操作日志</param>
    /// <returns>实际改动的行数</returns>
    /// <remarks>对齐 MVC 的 DisableSelect 动作：实体必须含 Boolean 类型 Enable 字段，权限要求为修改。</remarks>
    [EntityAuthorize(PermissionFlags.Update)]
    [DisplayName("Batch disable")]
    [HttpPost("/api/[area]/[controller]/disableSelect")]
    public virtual ApiResponse<Int32> DisableSelect(String reason = null) => SetEnableSelect(false, reason);

    private ApiResponse<Int32> SetEnableSelect(Boolean isEnable, String reason)
    {
        var act = L.T(isEnable ? "Batch enable" : "Batch disable");
        try
        {
            var count = EnableOrDisableSelect(isEnable, reason);

            return new ApiResponse<Int32> { Code = 0, Message = L.T("{0} succeeded! Total {1} rows", act, count), Data = count };
        }
        catch (Exception ex)
        {
            var fail = BuildFailResponse<ApiRow>(ex, act, null);
            return new ApiResponse<Int32> { Code = fail.Code, Message = fail.Message, FieldErrors = fail.FieldErrors };
        }
    }

    /// <summary>
    /// 批量启用或禁用
    /// </summary>
    /// <param name="isEnable">启用/禁用</param>
    /// <param name="reason">操作原因</param>
    /// <returns>成功更新的行数</returns>
    protected virtual Int32 EnableOrDisableSelect(Boolean isEnable, String reason)
    {
        var count = 0;
        var ids = GetRequest("keys").SplitAsInt();
        // 未选择任何数据时不能静默返回“成功 0 条”，否则前端误以为操作生效
        if (ids.Length == 0) throw new ApiException(CubeCode.ParamError.ToInt(), L.T("No data specified for operation."));

        var fields = Factory.AllFields;
        if (!fields.Any(f => f.Name.EqualIgnoreCase("enable")))
            throw new ApiException(CubeCode.ParamError.ToInt(), L.T("The entity does not support enabling or disabling."));

        if (ids.Length > 0 && fields.Any(f => f.Name.EqualIgnoreCase("enable")))
        {
            var log = LogProvider.Provider;
            foreach (var id in ids)
            {
                var entity = Factory.FindByKey(id);
                if (OnSetField(entity as TEntity, "Enable", isEnable))
                {
                    log.WriteLog("Update", entity);
                    log.WriteLog(entity.GetType(), isEnable ? "Enable" : "Disable", true, reason);

                    count += entity.Update();
                }
            }
        }

        return count;
    }

    /// <summary>设置指定布尔型字段的值</summary>
    /// <remarks>控制器可重载修改行为，例如设置启用禁用时，同步标记假删除</remarks>
    /// <param name="entity">实体对象</param>
    /// <param name="fieldName">字段名</param>
    /// <param name="value">数值</param>
    /// <returns>字段值已变更并保存时返回 true</returns>
    protected virtual Boolean OnSetField(TEntity entity, String fieldName, Boolean value)
    {
        if (entity == null || entity[fieldName].ToBoolean() == value) return false;

        if (!Valid(entity, DataObjectMethodType.Update, true)) return false;

        entity.SetItem(fieldName, value);

        return true;
    }
    #endregion

    #region 实体操作重载
    /// <summary>只把表单中实际出现的字段从模型复制到实体</summary>
    /// <remarks>
    /// 编辑表单只渲染部分字段时，未渲染字段不能被模型默认值覆盖；
    /// 复选框未提交表示未选中，按 false 处理；其它未提交字段保持原值。
    /// </remarks>
    /// <param name="target">目标实体</param>
    /// <param name="model">提交的模型</param>
    /// <param name="fields">当前表单的字段集合</param>
    /// <param name="keyName">主键名，跳过不覆盖</param>
    protected virtual void CopyFormFields(TEntity target, TModel model, FieldCollection fields, String keyName)
    {
        if (target == null || model == null || fields == null) return;

        var form = Request.HasFormContentType ? Request.Form : null;
        var targetType = typeof(TEntity);
        var modelType = model.GetType();
        foreach (var df in fields)
        {
            var name = df.Name;
            if (name.EqualIgnoreCase(keyName)) continue;
            if (df.ReadOnly) continue;

            var fi = Factory.Fields.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
            if (fi == null) continue;

            // 表单没有该字段时：布尔字段按未选中处理，其它字段保持原值
            var posted = form == null || form.ContainsKey(name);
            if (!posted && fi.Type != typeof(Boolean)) continue;

            var tpi = targetType.GetPropertyEx(name, true);
            var spi = modelType.GetPropertyEx(name, true);
            if (tpi == null || !tpi.CanWrite || spi == null || !spi.CanRead) continue;

            var value = spi.GetValue(model);

            // 只写字段留空表示不修改：编辑表单不回填密码，原样提交会把库中密码清空
            var writeOnly = df.ItemType.EqualIgnoreCase("password") || fi.Field?.ItemType.EqualIgnoreCase("password") == true;
            if (writeOnly && (value == null || value is String str && str.Length == 0)) continue;

            if (!posted) value = false;

            tpi.SetValue(target, value);
        }
    }

    /// <summary>添加实体对象</summary>
    /// <param name="entity">待插入的实体</param>
    /// <returns>受影响行数</returns>
    protected virtual Int32 OnInsert(TEntity entity) => entity.Insert();

    /// <summary>更新实体对象</summary>
    /// <param name="entity">待更新的实体</param>
    /// <returns>受影响行数</returns>
    protected virtual Int32 OnUpdate(TEntity entity)
    {
        if (Request.HasFormContentType)
        {
            // 遍历表单字段，部分字段可能有扩展
            foreach (var item in EditFormFields)
            {
                var field = (item as FormField)?.Expand;
                // 扩展字段处理：例如 Parameter 之类的大文本 Json 映射为参数类
                // Retain == true 时前端允许直接编辑原始 Json；如果该字段已被整体提交(Dirty==true)，保留用户原始输入，不再用展开子字段覆盖，避免丢失手工结构/未展示键
                // Retain == false 时前端不提供原始 Json 编辑，只能通过展开子字段提交，直接按子字段重编码，无需脏数据判断
                // 因此仅在 (Retain && Dirty) 场景跳过；其它场景执行 Decode + ReadForm + Encode
                if (field?.Decode != null && (!field.Retain || !(entity as IEntity).Dirtys[item.Name]))
                {
                    // 获取参数对象，展开参数，从表单字段接收参数
                    var p = field.Decode(entity);
                    if (p != null && p is not String)
                    {
                        // 保存参数对象
                        if (field.ReadForm(p, Request.Form))
                            entity.SetItem(item.Name, field.Encode?.Invoke(p) ?? p.ToJson(true));
                    }
                }
            }
        }

        return entity.Update();
    }

    /// <summary>删除实体对象</summary>
    /// <param name="entity">待删除的实体</param>
    /// <returns>受影响行数</returns>
    protected virtual Int32 OnDelete(TEntity entity) => entity.Delete();
    #endregion

    #region 导入Excel/Csv/Json/Zip
    /// <summary>合并导入。查出表中已有数据匹配，能匹配的更新，无法匹配的批量插入</summary>
    /// <remarks>
    /// 小表（&lt;10_000 行）整表加载内存匹配；大表按主键或唯一索引查询匹配。
    /// 匹配优先级：主键且新数据主键有值 → 唯一索引（所有列具备且非空） → 视为新增。
    /// </remarks>
    /// <param name="factory">实体工厂</param>
    /// <param name="list">新数据列表</param>
    /// <param name="context">导入上下文（含表头与字段）</param>
    /// <returns>受影响行数</returns>
    protected virtual Int32 OnMerge(IEntityFactory factory, IList<IEntity> list, ImportContext context)
    {
        if (list == null || list.Count == 0) return 0;

        // 扩展列在上下文中保留空字段占位，但合并只接收实体字段。
        var fields = context.Fields?.Where(field => field != null).ToArray();
        return factory.Merge(list, null, fields);
    }

    /// <summary>按已提供的主键或指定业务键合并表格行，并记录确认未变更的行数。</summary>
    protected Int32 MergeImportByKey(IEntityFactory factory, IList<IEntity> list, ImportContext context, String businessKeyName)
    {
        var fields = context.Fields.Where(field => field != null).ToArray();
        var businessKey = fields.First(field => field.Name == businessKeyName);
        var primaryKey = fields.FirstOrDefault(field => field == factory.Unique);
        var option = new BatchOption { FullInsert = true };
        var result = 0;
        foreach (var source in list)
        {
            var existing = primaryKey != null && source[primaryKey.Name].ToLong() > 0
                ? factory.FindByKey(source[primaryKey.Name])
                : factory.Find(businessKey.Equal(source[businessKey.Name]));
            var entity = existing ?? factory.Create();
            foreach (var field in fields)
                entity.SetItem(field.Name, source[field.Name]);
            if (existing == null)
                result += new[] { entity }.BatchInsert(option);
            else if (entity.HasDirty)
                result += entity.Update();
            else
                context.Unchanged++;
        }
        return result;
    }

    /// <summary>导入数据默认保存</summary>
    /// <remarks>
    /// 默认导入模式Auto，如果TotalCount是0则直接插入，否则按Merge合并处理。
    /// 默认合并逻辑：导入的新数据合并到旧数据，已有更新，没有则插入。主要按主键来查找判断是否已存在。
    /// 该方案并不全面，需要使用者自己重载来实现精细化的合并逻辑。
    /// 
    /// 因此，空表导入时，默认就是批量插入，拥有很好的性能；非空表时，合并会比较慢（一般是批量插入的10倍以上耗时）。
    /// 业务分区的数据（例如按天ds分区），如果导入某个分区数据，开发者可以重载，查询该分区行数赋值给TotalCount，促使父类实现在空数据时执行批量插入。
    /// </remarks>
    /// <param name="factory">实体工厂</param>
    /// <param name="list">新数据列表</param>
    /// <param name="context">导入上下文（含表头与字段）</param>
    /// <returns>成功导入的行数</returns>
    protected virtual Int32 OnImport(IEntityFactory factory, IList<IEntity> list, ImportContext context)
    {
        if (list.Count == 0) return 0;

        // 总行数
        var totalRows = 0L;
        if (context.TotalCount != null)
            totalRows = context.TotalCount.Value;
        else
        {
            totalRows = factory.Session.Count;
            if (totalRows < 10000) totalRows = (Int32)factory.FindCount();
            context.TotalCount = totalRows;
        }

        // 所有字段参与插入
        var option = new BatchOption { FullInsert = true };

        // 如果是当前实体类型，直接转换为强类型列表，提高性能
        if (factory == Factory && list[0] is TEntity)
        {
            var typed = list.Cast<TEntity>().ToList();
            return context.Mode switch
            {
                ImportMode.Insert => typed.BatchInsert(option),
                ImportMode.InsertIgnore => typed.BatchInsertIgnore(option),
                ImportMode.Replace => typed.BatchReplace(option),
                ImportMode.Upsert => typed.BatchUpsert(option),
                ImportMode.Merge => OnMerge(factory, list, context),
                _ => totalRows == 0 ? typed.BatchInsert(option) : OnMerge(factory, list, context),
            };
        }

        // 根据导入模式进行处理
        switch (context.Mode)
        {
            case ImportMode.Insert:
                // 仅插入，冲突即异常
                return list.BatchInsert(option);
            case ImportMode.InsertIgnore:
                // 插入忽略冲突
                return list.BatchInsertIgnore(option);
            case ImportMode.Replace:
                // 覆盖插入（替换）
                return list.BatchReplace(option);
            case ImportMode.Upsert:
                // 冲突时更新
                return list.BatchUpsert(option);
            case ImportMode.Merge:
                return OnMerge(factory, list, context);
            case ImportMode.Auto:
            default:
                {
                    // 判断已有数据，如果没有直接插入
                    if (totalRows == 0) return list.BatchInsert(option);

                    return OnMerge(factory, list, context);
                }
        }
    }

    /// <summary>固定表头导入所需的字段名。启用后同时拒绝无法识别的列；默认允许部分字段与扩展列。</summary>
    /// <param name="factory">本次导入的实体工厂</param>
    /// <returns>必需列的字段名</returns>
    protected virtual String[] GetRequiredImportColumns(IEntityFactory factory) => [];

    private static Dictionary<String, FieldItem> BuildImportColumnMap(IEntityFactory factory)
    {
        var columns = new Dictionary<String, FieldItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in factory.Fields)
            columns.TryAdd(field.Name, field);

        foreach (var field in factory.Fields)
        {
            if (!field.ColumnName.IsNullOrWhiteSpace()) columns.TryAdd(field.ColumnName, field);
            if (!field.DisplayName.IsNullOrWhiteSpace()) columns.TryAdd(field.DisplayName, field);
            var meta = new DataField(field);
            meta.Localize();
            if (!meta.DisplayName.IsNullOrWhiteSpace()) columns.TryAdd(meta.DisplayName, field);
        }

        return columns;
    }

    private static FieldItem[] MatchImportColumns(String[] headers, Dictionary<String, FieldItem> columns)
        => Array.ConvertAll(headers, header => columns.GetValueOrDefault(header));

    private static void ValidateImportColumns(IEntityFactory factory, String[] requiredColumns, String[] headers, FieldItem[] fields, String name)
    {
        var missing = requiredColumns
            .Where(column => !fields.Any(field => field?.Name.EqualIgnoreCase(column) == true))
            .Select(column =>
            {
                var field = factory.Fields.FirstOrDefault(f => f.Name.EqualIgnoreCase(column));
                if (field == null) return column;
                var meta = new DataField(field);
                meta.Localize();
                return meta.DisplayName.IsNullOrWhiteSpace() || meta.DisplayName.EqualIgnoreCase(column)
                    ? column
                    : $"{meta.DisplayName} ({column})";
            }).ToArray();

        // 计算字段也可能随 MVC 模板导出，维持其原有的扩展列映射方式。
        var extra = headers.Where((header, i) => fields[i] == null && !header.IsNullOrWhiteSpace()
            && (requiredColumns.Length == 0 || !factory.AllFields.Any(field => header.EqualIgnoreCase(field.Name, field.DisplayName))))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var duplicates = fields.Select((field, i) => (Field: field, Header: headers[i]))
            .Where(item => item.Field != null).GroupBy(item => item.Field)
            .Where(group => group.Count() > 1).SelectMany(group => group.Select(item => item.Header)).ToArray();
        var messages = new List<String>();
        if (missing.Length > 0) messages.Add(L.T("Missing required columns: {0}.", String.Join(", ", missing)));
        if (extra.Length > 0) messages.Add(L.T("Unrecognized columns: {0}.", String.Join(", ", extra)));
        if (duplicates.Length > 0) messages.Add(L.T("Columns mapped to the same field: {0}.", String.Join(", ", duplicates)));

        if (messages.Count > 0)
            throw new ApiException(CubeCode.ParamError.ToInt(),
                L.T("Import headers in [{0}] do not match. {1}", name, String.Join(" ", messages)));
    }

    /// <summary>导入Excel</summary>
    /// <param name="name">文件名</param>
    /// <param name="stream">数据流。可能来自上传文件，也可能来自解压缩文件</param>
    /// <param name="factory">实体工厂。不一定是当前实体类</param>
    /// <param name="page">分页请求参数</param>
    /// <returns>成功导入的行数</returns>
    protected virtual Int32 ImportExcel(String name, Stream stream, IEntityFactory factory, Pager page)
    {
        using var span = DefaultTracer.Instance?.NewSpan(nameof(ImportExcel), new { name, entity = factory?.EntityType.FullName });

        using var reader = new NewLife.Office.Excel.ExcelReader(stream, Encoding.UTF8);

        var context = new ImportContext { Name = name, Stream = stream, Page = page };
        context["_reader"] = reader;
        context.Sheet = reader.Sheets?.FirstOrDefault();
        if (context.Sheet == null)
        {
            GetImportReport();
            return 0;
        }

        // ReadRows 不保留稀疏行号；工作表快照提供行对应的实际坐标。
        var sheet = reader.ReadWorksheet(context.Sheet);
        var rows = sheet.Rows.Select((row, index) => ((sheet.ActualRowNumbers?[index] ?? index) + 1, row));
        var result = ImportTable(factory, context, rows, L.T("Import Excel"));
        span?.Value = result;
        return result;
    }

    /// <summary>导入Csv</summary>
    /// <param name="name">文件名</param>
    /// <param name="stream">数据流。可能来自上传文件，也可能来自解压缩文件</param>
    /// <param name="factory">实体工厂。不一定是当前实体类</param>
    /// <param name="page">分页请求参数</param>
    /// <returns>成功导入的行数</returns>
    protected virtual Int32 ImportCsv(String name, Stream stream, IEntityFactory factory, Pager page)
    {
        using var span = DefaultTracer.Instance?.NewSpan(nameof(ImportCsv), new { name, entity = factory?.EntityType.FullName });
        using var reader = new CsvFile(stream, true);
        var context = new ImportContext { Name = name, Stream = stream, Page = page };
        context["_reader"] = reader;
        var result = ImportTable(factory, context, reader.ReadAll().Select((row, index) => (index + 1, (Object[])row)), L.T("Import CSV"));
        span?.Value = result;
        return result;
    }

    private Int32 ImportTable(IEntityFactory factory, ImportContext context, IEnumerable<(Int32 Number, Object[] Cells)> rows, String action)
    {
        var report = GetImportReport();
        var columns = BuildImportColumnMap(factory);
        var required = GetRequiredImportColumns(factory);
        String[] firstHeaders = null;
        var list = new List<IEntity>();
        var result = 0;
        var total = 0;
        var batchSize = XCodeSetting.Current.BatchSize;
        if (batchSize <= 0) batchSize = 10_000;

        foreach (var (number, row) in rows)
        {
            if (row.All(cell => (cell + "").IsNullOrWhiteSpace())) continue;
            if (context.Fields == null)
            {
                var headers = Array.ConvertAll(row, item => (item + "").Trim());
                var labels = headers.Where(header => !header.IsNullOrWhiteSpace()).ToArray();
                if (labels.Length == 1 && labels[0].StartsWithIgnoreCase("说明：", "说明:", "Note:", "Instructions:")) continue;

                firstHeaders ??= headers;
                var fields = MatchImportColumns(headers, columns);
                if (required.Length > 0)
                    ValidateImportColumns(factory, required, headers, fields, context.Name);
                else if (!fields.Any(field => field != null))
                    continue;

                context.Headers = headers;
                context.Fields = fields;
                var map = String.Join(",", headers.Select((header, i) => $"{header}=>{fields[i]?.Name}"));
                WriteLog(action, true, L.T("Header-to-field mapping [{0}]: {1}", headers.Length, map));
                continue;
            }

            total++;
            report.Total++;
            var entity = ReadImportRow(factory, context, row, number, required, report);
            if (entity?.HasDirty != true) continue;

            list.Add(entity);
            if (list.Count >= batchSize)
                result += SaveImportBatch(factory, list, context, report);
        }

        if (context.Fields == null && (firstHeaders != null || required.Length > 0))
        {
            firstHeaders ??= [];
            ValidateImportColumns(factory, required, firstHeaders, MatchImportColumns(firstHeaders, columns), context.Name);
        }

        if (list.Count > 0)
            result += SaveImportBatch(factory, list, context, report);
        WriteLog(action, true, L.T("Imported [{0}]: {1} rows total, {2} succeeded.", context.Name, total, result));
        return result;
    }

    private IEntity ReadImportRow(IEntityFactory factory, ImportContext context, Object[] row, Int32 number, String[] required, ImportReport report)
    {
        var entity = factory.Create();
        var source = context.Sheet ?? context.Name;
        for (var i = 0; i < context.Fields.Length; i++)
        {
            var field = context.Fields[i];
            var header = context.Headers[i];
            var value = i < row.Length ? row[i] : null;
            var blank = (value + "").IsNullOrWhiteSpace();
            if (field != null && blank && required.Contains(field.Name, StringComparer.OrdinalIgnoreCase))
            {
                report.AddError(number, L.T("A value is required."), source, header);
                return null;
            }
            if (i >= row.Length || header.IsNullOrWhiteSpace()) continue;

            try
            {
                if (field == null)
                {
                    entity[header] = value;
                    continue;
                }

                Object converted;
                if (required.Length > 0 && !blank && field.Type == typeof(Boolean))
                {
                    var text = (value + "").Trim();
                    if (text.EqualIgnoreCase("true", "1", "yes", "y", "on", "是"))
                        converted = true;
                    else if (text.EqualIgnoreCase("false", "0", "no", "n", "off", "否"))
                        converted = false;
                    else
                    {
                        report.AddError(number, L.T("The value is not a valid boolean."), source, header);
                        return null;
                    }
                }
                else if (required.Length > 0 && !blank && field.Type.IsEnum)
                {
                    var text = (value + "").Trim();
                    var labels = EnumLocalization.GetDescriptions(field.Type);
                    if (Enum.TryParse(field.Type, text, true, out var parsed) && Enum.IsDefined(field.Type, parsed))
                        converted = parsed;
                    else if (labels.Any(label => text.EqualIgnoreCase(label.Value)))
                        converted = Enum.ToObject(field.Type, labels.First(label => text.EqualIgnoreCase(label.Value)).Key);
                    else
                    {
                        report.AddError(number, L.T("Choose a valid value for this column."), source, header);
                        return null;
                    }
                }
                else if (!blank && field.Type == typeof(DateTime) && (value + "").Length == 8 && (value + "").ToInt() > 19700101)
                {
                    converted = (value + "").ToDateTime();
                    if (required.Length > 0 && (DateTime)converted == DateTime.MinValue)
                        throw new FormatException();
                }
                else if (required.Length > 0 && !blank && field.Type != typeof(String))
                    converted = Convert.ChangeType(value + "", field.Type);
                else
                    converted = value.ChangeType(field.Type);

                if (required.Length > 0 && field.Type == typeof(String) && field.Length > 0 && converted is String textValue && textValue.Length > field.Length)
                {
                    report.AddError(number, L.T("The value must be at most {0} characters.", field.Length), source, header);
                    return null;
                }
                entity.SetItem(field.Name, converted);
            }
            catch (Exception ex)
            {
                WriteLog(L.T("Import row"), false, ex.GetTrue().Message);
                report.AddError(number, L.T("Check the value and format for this column."), source, header);
                return null;
            }
        }
        return entity;
    }

    /// <summary>导入Json</summary>
    /// <param name="name">文件名</param>
    /// <param name="stream">数据流。可能来自上传文件，也可能来自解压缩文件</param>
    /// <param name="factory">实体工厂。不一定是当前实体类</param>
    /// <param name="page">分页请求参数</param>
    /// <returns>成功导入的行数</returns>
    protected virtual Int32 ImportJson(String name, Stream stream, IEntityFactory factory, Pager page)
    {
        using var span = DefaultTracer.Instance?.NewSpan(nameof(ImportJson), new { name, entity = factory?.EntityType.FullName });

        var json = new JsonParser(stream.ToStr());

        var report = GetImportReport();
        var list = new List<IEntity>();
        var total = 0;
        var blank = 0;
        var result = 0;
        var batchSize = XCodeSetting.Current.BatchSize;
        if (batchSize <= 0) batchSize = 10_000;
        var context = new ImportContext { Name = name, Stream = stream, Page = page };
        context["_json"] = json;

        // 解析json，仅支持数组根节点，其它格式给出明确错误
        var items = json.Decode() as IList<Object>;
        if (items == null) throw new XException("JSON import only supports array format.");

        foreach (var item in items)
        {
            var data = item as IDictionary<String, Object>;

            // 非对象元素（如标量）无法映射字段，跳过，且不计入数据总行数
            if (data == null)
            {
                report.Invalid++;
                blank++;
                continue;
            }
            total++;
            report.Total++;

            // 实例化实体对象，读取一行，逐个字段赋值
            var entity = factory.Create();
            try
            {
                foreach (var elm in data)
                {
                    var field = factory.Fields.FirstOrDefault(e => elm.Key.EqualIgnoreCase(e.Name, e.DisplayName));
                    if (field != null)
                        entity.SetItem(field.Name, elm.Value.ChangeType(field.Type));
                    else
                        entity[elm.Key] = elm.Value;
                }
            }
            catch (Exception ex)
            {
                WriteLog(L.T("Import row"), false, ex.GetTrue().Message);
                report.AddError(total + blank, L.T("Check the values and formats in this row."), name);
                continue;
            }

            if ((entity as IEntity).HasDirty) list.Add(entity);

            // 如果足够一批，先保存一批
            if (list.Count >= batchSize)
            {
                result += SaveImportBatch(factory, list, context, report);
                span?.Value = result;
            }
        }

        // 保存数据
        if (list.Count > 0)
        {
            result += SaveImportBatch(factory, list, context, report);
        }

        var msg = L.T("Imported [{0}]: {1} rows total, {2} succeeded, {3} invalid.", name, total, result, blank);
        WriteLog(L.T("Import JSON"), true, msg);
        span?.Value = result;

        return result;
    }

    /// <summary>从数据流导入Zip。内部文件</summary>
    /// <param name="name">文件名</param>
    /// <param name="stream">数据流。可能来自上传文件，也可能来自解压缩文件</param>
    /// <param name="factory">实体工厂。不一定是当前实体类</param>
    /// <param name="page">分页请求参数</param>
    /// <returns>成功导入的行数</returns>
    protected virtual Int32 ImportZip(String name, Stream stream, IEntityFactory factory, Pager page)
    {
        using var span = DefaultTracer.Instance?.NewSpan(nameof(ImportZip), new { name, entity = factory?.EntityType.FullName });

        // 解压并读取数据集
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);

        var result = 0;
        foreach (var entry in zip.Entries)
        {
            if (entry.Length <= 0) continue;

            var ext = Path.GetExtension(entry.Name).ToLower();
            // 无扩展名的文件无法识别类型，跳过该文件，不中止整个导入
            if (ext.IsNullOrEmpty()) continue;

            var entryName = entry.Name[..^ext.Length];
            var type = Type.GetType(entryName) ?? entryName.GetTypeEx();
            //if (type != null && !type.As<IEntity>()) return 0;

            // 从名称定位实体工厂
            var factory2 = type != null && type.As<IEntity>() ? type?.AsFactory() : null;
            if (factory2 == null)
            {
                type = Factory.EntityType;
                if (entryName.EqualIgnoreCase(type.Name, type.FullName)) factory2 = Factory;
            }
            factory2 ??= factory;
            span?.AppendTag($"{entry.Name}=>{factory2?.EntityType.FullName}");

            // 仅解析当前控制器对应的数据集，其它数据交给 OnImportZip 重载处理
            using var entryStream = entry.Open();
            result += ext switch
            {
                ".xls" or ".xlsx" => ImportExcel(entryName, entryStream, factory2, page),
                ".csv" => ImportCsv(entryName, entryStream, factory2, page),
                ".json" => ImportJson(entryName, entryStream, factory2, page),
                ".zip" => ImportZip(entryName, entryStream, factory2, page),
                ".db" => ImportDb(entryName, entryStream, factory2, page),
                _ => 0,
            };
            span?.Value = result;
        }

        var msg = L.T("Imported [{0}]: {1} rows succeeded.", name, result);
        WriteLog(L.T("Import ZIP"), true, msg);
        span?.Value = result;

        return result;
    }

    /// <summary>导入Zip时，处理附属数据集或自定义导入逻辑</summary>
    /// <remarks>根据名称反射实体工厂，然后批量插入数据库</remarks>
    /// <param name="name">文件名</param>
    /// <param name="stream">数据流。可能来自上传文件，也可能来自解压缩文件</param>
    /// <param name="factory">实体工厂。不一定是当前实体类</param>
    /// <param name="page">分页请求参数</param>
    protected virtual Int32 ImportDb(String name, Stream stream, IEntityFactory factory, Pager page)
    {
        if (factory == null) return 0;

        using var span = DefaultTracer.Instance?.NewSpan(nameof(ImportDb), new { name, entity = factory?.EntityType.FullName });
        var list = new List<IEntity>();
        var batchSize = XCodeSetting.Current.BatchSize;
        if (batchSize <= 0) batchSize = 10_000;

        var total = 0;
        var result = 0;
        var context = new ImportContext { Name = name, Stream = stream, Page = page };
        var report = GetImportReport();
        foreach (var entity in factory.Read(stream))
        {
            total++;
            report.Total++;
            list.Add(entity);

            if (list.Count >= batchSize)
            {
                span?.Value += list.Count;
                result += SaveImportBatch(factory, list, context, report);
                list.Clear();
                span?.Value = result;
            }
        }

        if (list.Count > 0)
        {
            span?.Value += list.Count;
            result += SaveImportBatch(factory, list, context, report);
        }

        var msg = L.T("Imported [{0}]: {1} rows total, {2} succeeded.", name, total, result);
        WriteLog(L.T("Import DB"), true, msg);
        span?.Value = result;

        return result;
    }
    #endregion

    #region 文件上传
    // 禁止上传的危险文件扩展名（可执行文件、脚本、服务端解析文件等）
    private static readonly HashSet<String> _dangerousExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".dll", ".bat", ".cmd", ".ps1", ".sh", ".php", ".asp", ".aspx",
        ".jsp", ".vbs", ".wsf", ".jar", ".msi", ".scr", ".pif", ".com", ".cpl",
    };

    /// <summary>校验上传文件合法性。子类可重载以实现自定义校验规则</summary>
    /// <param name="file">上传文件</param>
    /// <param name="error">校验失败时的错误信息</param>
    /// <returns>是否合法</returns>
    protected virtual Boolean ValidateUploadFile(IFormFile file, out String error)
    {
        if (file == null || file.Length == 0)
        {
            error = L.T("No file was received");
            return false;
        }

        var ext = Path.GetExtension(file.FileName);
        if (!ext.IsNullOrEmpty() && _dangerousExtensions.Contains(ext))
        {
            error = L.T("Files of type {0} cannot be uploaded", ext);
            return false;
        }

        // 体积上限：防止超大文件耗尽内存与磁盘（0 表示不限制）
        var maxMb = CubeSetting.Current.UploadMaxSize;
        if (maxMb > 0 && file.Length > maxMb * 1024L * 1024L)
        {
            error = L.T("The file size must not exceed {0} MB.", maxMb);
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>上传附件，关联当前实体。路由为 POST /api/{area}/{controller}/attachments</summary>
    /// <param name="file">上传文件</param>
    /// <param name="id">实体主键。大于零时关联已有实体；为零时属新增场景，以临时实体归类路径，表单保存后通过 attachmentIds 绑定主记录</param>
    /// <param name="title">附件标题（主记录显示名）。为空时使用 entity.ToString()；新增场景下主记录尚未保存，可传入预期标题</param>
    /// <returns>附件编号、文件路径、MIME 类型</returns>
    [HttpPost("/api/[area]/[controller]/attachments")]
    [EntityAuthorize(PermissionFlags.Insert, PermissionFlags.Update)]
    [Idempotent]
    public virtual async Task<ActionResult> Attachments(IFormFile file, String id = null, String title = null)
    {
        if (!ValidateUploadFile(file, out var error))
            return Json(CubeCode.ParamError.ToInt(), error);

        TEntity entity;
        if (!id.IsNullOrEmpty())
            entity = FindData(id) ?? CreateNewEntity();
        else
            entity = CreateNewEntity();

        Attachment att;
        try
        {
            att = await SaveFile(entity, file, null, null);
            if (!title.IsNullOrEmpty())
            {
                att.Title = title;
                att.Update();
            }
        }
        catch (Exception ex)
        {
            return Json(0, null, ex);
        }

        var url = ViewHelper.GetAttachmentUrl(att);
        return Json(0, null, new { attId = att.Id, filePath = url, contentType = att.ContentType });
    }

    /// <summary>创建空白实体并清空自增主键</summary>
    /// <remarks>
    /// 新版 XCode 的 DataScopeFilter 已跳过主键预填，这里保留清零以兼容仍使用旧版 XCode 的运行时。
    /// 旧版会把 IUserScope.UserId 映射到 User.Id，使新建 User 实体带出当前登录用户的主键。
    /// </remarks>
    /// <returns>新的实体实例</returns>
    private TEntity CreateNewEntity()
    {
        var entity = Factory.Create(true) as TEntity;

        if (entity != null && Factory.Unique != null)
        {
            // 仅清空数值型主键（自增/雪花），字符串与 Guid 主键保持默认值
            var tc = Type.GetTypeCode(Factory.Unique.Type);
            if (tc is TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64)
                entity[Factory.Unique.Name] = 0;
        }

        return entity;
    }

    /// <summary>从请求 QueryString 或表单中读取 attachmentIds 参数</summary>
    /// <returns>附件 Id 数组；无则返回空数组</returns>
    protected virtual Int64[] GetAttachmentIds()
    {
        if (Request.Query.TryGetValue("attachmentIds", out var qv) && qv.Count > 0)
            return qv.Select(s => s.ToLong()).Where(id => id > 0).ToArray();
        if (Request.HasFormContentType && Request.Form.TryGetValue("attachmentIds", out var fv) && fv.Count > 0)
            return fv.Select(s => s.ToLong()).Where(id => id > 0).ToArray();
        return [];
    }

    /// <summary>将通过独立上传的临时附件绑定到已保存主记录。补写 Key/Title/Url 字段</summary>
    /// <param name="entity">主记录实体，需已保存并持有主键</param>
    /// <returns>绑定附件后的异步任务</returns>
    protected virtual Task BindAttachments(TEntity entity)
    {
        var ids = GetAttachmentIds();
        if (ids == null || ids.Length == 0) return Task.CompletedTask;

        var uid = Factory.Unique != null ? entity[Factory.Unique] : null;
        if (uid == null) return Task.CompletedTask;

        var key = uid + "";
        var title = entity + "";
        var ss = GetControllerAction();
        var url = $"/{ss[0]}/{ss[1]}?id={key}";

        foreach (var attId in ids)
        {
            var att = Attachment.FindById(attId);
            if (att == null) continue;

            att.Key = key;
            if (!title.IsNullOrEmpty()) att.Title = title;
            if (att.Url.IsNullOrEmpty()) att.Url = url;
            att.Update();
        }

        return Task.CompletedTask;
    }

    /// <summary>保存所有上传文件，并保存附件访问路径到实体对象的对应属性</summary>
    /// <param name="entity">实体对象</param>
    /// <param name="uploadPath">上传目录。为空时默认UploadPath配置</param>
    /// <returns>已保存文件的可访问地址列表</returns>
    protected virtual async Task<IList<String>> SaveFiles(TEntity entity, String uploadPath = null)
    {
        var rs = new List<String>();
        var list = new List<String>();

        if (!Request.HasFormContentType) return list;

        var files = Request.Form.Files;
        var fields = Factory.Fields;
        foreach (var fi in fields)
        {
            var dc = fi.Field;
            if (dc.IsAttachment())
            {
                // 允许一次性上传多个文件到服务端
                foreach (var file in files)
                {
                    if (file.Name.EqualIgnoreCase(fi.Name, fi.Name + "_attachment"))
                    {
                        var att = await SaveFile(entity, file, uploadPath, null);
                        if (att != null)
                        {
                            var url = ViewHelper.GetAttachmentUrl(att);
                            list.Add(url);
                            rs.Add(url);
                        }
                    }
                }

                if (list.Count > 0)
                {
                    entity.SetItem(fi.Name, list.Join(";"));
                    list.Clear();
                }
            }
        }

        return rs;
    }

    /// <summary>保存单个文件。新建附件</summary>
    /// <param name="entity">实体对象。读取主键与标题，不修改实体对象</param>
    /// <param name="file">文件</param>
    /// <param name="uploadPath">上传目录，默认使用UploadPath配置</param>
    /// <param name="fileName">文件名，如若指定则忽略前面的目录</param>
    /// <returns>已保存的附件实体</returns>
    protected virtual async Task<Attachment> SaveFile(TEntity entity, IFormFile file, String uploadPath, String fileName)
    {
        if (file == null) throw new ArgumentNullException(nameof(file));
        if (fileName.IsNullOrEmpty()) fileName = file.FileName;

        using var span = DefaultTracer.Instance?.NewSpan(nameof(SaveFile), new { name = file.Name, fileName, uploadPath });

        var id = Factory.Unique != null ? entity[Factory.Unique] : null;
        var att = new Attachment
        {
            Category = typeof(TEntity).Name,
            Key = id + "",
            Title = entity + "",
            //FileName = fileName ?? file.FileName,
            ContentType = file.ContentType,
            Size = file.Length,
            Enable = true,
            UploadTime = DateTime.Now,
        };

        if (id != null)
        {
            var ss = GetControllerAction();
            att.Url = $"/{ss[0]}/{ss[1]}?id={id}";
        }

        var rs = false;
        var msg = "";
        try
        {
            // 上传流使用完毕后立即释放，避免文件句柄泄漏；保存完成后回调与上传流无关
            {
                using var stream = file.OpenReadStream();
                rs = await att.SaveFile(stream, uploadPath, fileName);
            }

            // 保存完成后回调。默认广播附件；子类可重载，在广播前执行额外处理（如向压缩包注入配置）
            await OnFileSaved(entity, att, uploadPath, file);
        }
        catch (Exception ex)
        {
            rs = false;
            msg = ex.Message;
            span?.SetError(ex, att);

            throw;
        }
        finally
        {
            // 写日志
            var type = entity.GetType();
            var log = LogProvider.Provider.CreateLog(type, L.T("Upload"), rs, L.T("Uploaded {0} to {1}, saved as {2}", file.FileName, uploadPath, att.FilePath) + " " + msg, 0, null, UserHost);
            log.LinkId = id.ToLong();
            log.SaveAsync();
        }

        return att;
    }

    /// <summary>保存文件完成后回调。默认广播附件到分布式存储；子类可重载，在广播前执行额外处理</summary>
    /// <param name="entity">实体对象</param>
    /// <param name="att">附件实体</param>
    /// <param name="uploadPath">上传目录</param>
    /// <param name="file">上传文件</param>
    /// <returns>文件保存后的异步任务</returns>
    protected virtual async Task OnFileSaved(TEntity entity, Attachment att, String uploadPath, IFormFile file)
    {
        // 广播指定附件在当前节点可用
        var fileStorage = HttpContext.RequestServices.GetService<IFileStorage>();
        if (fileStorage != null)
        {
            // 忽略异常
            try
            {
                await fileStorage.PublishNewFileAsync(att.Id, att.FilePath, HttpContext.RequestAborted);
            }
            catch (Exception ex2)
            {
                DefaultSpan.Current?.SetError(ex2);
            }
        }
    }
    #endregion
}
