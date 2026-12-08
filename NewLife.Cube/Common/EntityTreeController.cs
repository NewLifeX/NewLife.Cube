using System.ComponentModel;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.ViewModels;
using NewLife.Reflection;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>实体树控制器基类</summary>
/// <typeparam name="TEntity"></typeparam>
public class EntityTreeController<TEntity> : EntityTreeController<TEntity, TEntity> where TEntity : EntityTree<TEntity>, new() { }

/// <summary>实体树控制器基类</summary>
/// <typeparam name="TEntity"></typeparam>
/// <typeparam name="TModel">数据模型，用于接口数据传输</typeparam>
public class EntityTreeController<TEntity, TModel> : EntityController<TEntity, TModel> where TEntity : EntityTree<TEntity>, new()
{
    /// <summary>树形实体按树渲染列表（前端据 /meta 的 setting.tree 组装父子层级）</summary>
    protected override Boolean EnableTree => true;

    static EntityTreeController()
    {
        var type = typeof(TEntity);
        var all = Entity<TEntity>.Meta.AllFields;
        //var list = new List<FieldItem>();
        var list = ListFields;
        var set = type.GetValue("Setting") as IEntityTreeSetting;
        var k = 0;
        var names = new String[] { set.Key, "TreeNodeName" };
        foreach (var item in names)
        {
            var fi = all.FirstOrDefault(e => e.Name.EqualIgnoreCase(item));
            if (fi != null)
            {
                list.RemoveField(item);
                list.Insert(k++, list.Create(fi));
            }
        }

        foreach (var item in all)
        {
            if (set != null && item.Name.EqualIgnoreCase(set.Parent))
            {
                // 前端按父字段组装树形层级：保留在列表字段中但默认隐藏，值随行下发（投影只下发字段集合内的字段）
                var df = list.GetField(item.Name) ?? list.Add(item);
                if (df is ListField lf) lf.Visible = false;
                continue;
            }

            if (set != null && item.Name.EqualIgnoreCase(set.Name))
            {
                list.RemoveField(item.Name);
                continue;
            }

            var pi = type.GetProperty(item.Name);
            if (pi == null || pi.GetCustomAttribute<DisplayNameAttribute>() == null)
            {
                list.RemoveField(item.Name);
                continue;
            }

            //if (!list.Contains(item)) list.Insert(k++, item);
        }

        //ListFields.Clear();
        //ListFields.AddRange(list);
    }

    /// <summary>实体树配置</summary>
    /// <returns>实体树配置（父字段、排序字段等）</returns>
    protected IEntityTreeSetting GetSetting()
    {
        //var set = EntityTree<TEntity>.Setting;
        var set = typeof(EntityTree<TEntity>).GetValue("Setting") as IEntityTreeSetting;
        return set;
    }

    /// <summary>实体树的数据来自缓存</summary>
    /// <param name="p">分页与搜索参数</param>
    /// <returns>来自实体缓存的树形数据</returns>
    protected override IEnumerable<TEntity> Search(Pager p)
    {
        // 一页显示全部菜单，取自缓存
        p.PageSize = 10000;

        var set = GetSetting();
        if (set != null && !set.Parent.IsNullOrEmpty())
        {
            var pkey = p[set.Parent].ToInt(-1);
            if (pkey >= 0)
                return EntityTree<TEntity>.FindAllChildsByParent(pkey);
        }

        var list = EntityTree<TEntity>.Root.AllChilds;

        // 树形列表默认取缓存全量，但搜索区的其它条件仍需生效，否则填了没反应。
        // 命中节点后保留其祖先链，保证层级结构不断裂
        return FilterBySearch(list, p);
    }

    /// <summary>按搜索区条件过滤树节点，并保留命中节点的祖先以维持层级</summary>
    /// <param name="source">全量树节点</param>
    /// <param name="p">分页与搜索参数</param>
    /// <returns>过滤后的节点集合；无条件命中时返回原集合</returns>
    protected virtual IEnumerable<TEntity> FilterBySearch(IEnumerable<TEntity> source, Pager p)
    {
        if (source == null) return [];

        var all = source as IList<TEntity> ?? source.ToList();
        var fields = OnGetFields(ViewKinds.Search, null);

        // 收集所有非空搜索条件（父级与时间区间由上层处理，这里不重复）
        var conditions = new List<(String Name, String Value)>();
        foreach (var item in fields)
        {
            if (item is not SearchField sf || sf.Name.IsNullOrEmpty()) continue;
            // 关键字与树父级另有处理，不能当普通等值条件比（实体上没有 q 这一列）
            if (IgnoreSearchNames.Contains(sf.Name, StringComparer.OrdinalIgnoreCase)) continue;
            if (sf.Name.EqualIgnoreCase("q") || sf.Name.EqualIgnoreCase("Q")) continue;

            var value = p[sf.Name];
            if (value.IsNullOrWhiteSpace()) continue;

            conditions.Add((sf.Name, value.Trim()));
        }

        var key = p["Q"];
        if (key.IsNullOrEmpty()) key = p["q"];
        var keyword = key?.Trim();

        if (keyword.IsNullOrEmpty() && conditions.Count == 0) return all;

        Boolean Matches(TEntity entity)
        {
            if (!keyword.IsNullOrEmpty())
            {
                // 关键字命中任一字符串字段，或本地化后的显示名（中文名不在 Name 里，只在 GetDisplayName 的翻译结果里）
                var hit = Factory.Fields
                    .Where(e => e.Type == typeof(String))
                    .Any(e => (entity[e.Name] as String)?.Contains(keyword, StringComparison.OrdinalIgnoreCase) == true);
                if (!hit && entity is IMenu menu)
                {
                    var title = NewLife.Cube.Membership.MenuHelper.GetDisplayName(menu);
                    hit = title != null && title.Contains(keyword, StringComparison.OrdinalIgnoreCase);
                }
                if (!hit) return false;
            }

            foreach (var (name, value) in conditions)
            {
                if (!String.Equals(entity[name] + "", value, StringComparison.OrdinalIgnoreCase)) return false;
            }

            return true;
        }

        var hits = all.Where(Matches).ToList();
        if (hits.Count == 0) return [];

        // 补上祖先链：树形列表断掉父节点会导致前端组装失败
        var keep = new HashSet<TEntity>();
        foreach (var entity in hits)
        {
            var node = entity as IEntityTree;
            var guard = 0;
            while (node is TEntity current && keep.Add(current) && guard++ < 16)
            {
                node = node.Parent as IEntityTree;
            }
        }

        return all.Where(e => keep.Contains(e)).ToList();
    }
    /// <summary>搜索区里由基类自行处理、不参与逐字段过滤的字段名</summary>
    static readonly String[] IgnoreSearchNames = ["ParentId", "ParentID", "dtStart", "dtEnd"];

    ///// <summary>要导出Xml的对象</summary>
    ///// <returns></returns>
    //protected override Object OnExportXml()
    //{
    //    return EntityTree<TEntity>.Root.Childs;
    //}

    ///// <summary>要导出Json的对象</summary>
    ///// <returns></returns>
    //protected override Object OnExportJson()
    //{
    //    return EntityTree<TEntity>.Root.Childs;
    //}

    /// <summary>上升</summary>
    /// <param name="id">主键</param>
    /// <returns>上移后重定向到列表页</returns>
    [DisplayName("Move up")]
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPatch]
    public ActionResult Up(Int32 id)
    {
        var menu = FindById(id);

        if (Valid(menu, DataObjectMethodType.Update, true))
            menu.Up();

        return RedirectToAction("Index");
    }

    /// <summary>下降</summary>
    /// <param name="id">主键</param>
    /// <returns>下移后重定向到列表页</returns>
    [DisplayName("Move down")]
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPatch]
    public ActionResult Down(Int32 id)
    {
        var menu = FindById(id);

        if (Valid(menu, DataObjectMethodType.Update, true))
            menu.Down();

        return RedirectToAction("Index");
    }

    /// <summary>根据Id查找节点</summary>
    /// <param name="id">主键</param>
    /// <returns>实体对象，未找到时返回 null</returns>
    protected static TEntity FindById(Int32 id)
    {
        var key = Factory.Unique.Name;
        return EntityTree<TEntity>.Meta.Cache.Find(e => (Int32)e[key] == id);
    }
}

/// <summary>实体树控制器基类</summary>
/// <typeparam name="TEntity"></typeparam>
public class EntityTreeApiController<TEntity> : EntityTreeApiController<TEntity, TEntity> where TEntity : EntityTree<TEntity>, new() { }

/// <summary>
/// WebApi实体树控制器基类
/// </summary>
/// <typeparam name="TEntity"></typeparam>
/// <typeparam name="TModel"></typeparam>
public class EntityTreeApiController<TEntity, TModel> : EntityTreeController<TEntity, TModel> where TEntity : EntityTree<TEntity>, new()
{
    /// <summary>上升</summary>
    /// <param name="id">主键</param>
    /// <returns>上移结果；API 版返回 JSON 响应</returns>
    [DisplayName("Move up")]
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPost]
    public new virtual IActionResult Up(Int32 id)
    {
        var menu = FindById(id);
        if (menu == null)
            return Json(404, L.T("Data does not exist."));

        if (Valid(menu, DataObjectMethodType.Update, true))
            menu.Up();

        return Json(0, L.T("Moved up successfully."), menu);
    }

    /// <summary>下降</summary>
    /// <param name="id">主键</param>
    /// <returns>下移结果；API 版返回 JSON 响应</returns>
    [DisplayName("Move down")]
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPost]
    public new virtual IActionResult Down(Int32 id)
    {
        var menu = FindById(id);
        if (menu == null)
            return Json(404, L.T("Data does not exist."));

        if (Valid(menu, DataObjectMethodType.Update, true))
            menu.Down();

        return Json(0, L.T("Moved down successfully."), menu);
    }
}
