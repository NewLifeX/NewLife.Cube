using System.Collections.Concurrent;
using NewLife.Caching;

namespace NewLife.Cube;

/// <summary>基于内存实现的会话</summary>
public class SessionProvider
{
    /// <summary>默认全局实例</summary>
    public static SessionProvider Instance { get; } = new();

    /// <summary>有效期</summary>
    public TimeSpan Expire { get; set; } = TimeSpan.FromMinutes(20);

    /// <summary>会话存储</summary>
    public ICache Cache { get; set; } = new MemoryCache { Expire = 20 * 60, Period = 60 };

    /// <summary>根据会话标识获取session</summary>
    /// <param name="sessionKey"></param>
    /// <returns></returns>
    public virtual IDictionary<String, Object> GetSession(String sessionKey)
    {
        if (sessionKey.IsNullOrEmpty()) return null;

        // 采用哈希结构。内存缓存用并行字段，Redis用Set
        var dic = Cache.GetDictionary<Object>(sessionKey);
        Cache.SetExpire(sessionKey, Expire);

        //!! 临时修正可空字典的BUG
        if (Cache is MemoryCache mc && dic is not NullableDictionary2<String, Object>)
        {
            dic = new NullableDictionary2<String, Object>(dic, StringComparer.Ordinal);
            mc.Set(sessionKey, dic);
        }

        return dic;
    }

    /// <summary>移除会话。用于强制踢下线等场景</summary>
    /// <param name="sessionKey">会话标识</param>
    public virtual void RemoveSession(String sessionKey)
    {
        if (sessionKey.IsNullOrEmpty()) return;

        Cache.Remove(sessionKey);
    }

    /// <summary>移除指定用户的全部会话。用于撤销令牌、强制下线等需要立即让登录状态失效的场景</summary>
    /// <param name="userId">用户编号</param>
    /// <returns>实际移除的会话数</returns>
    public virtual Int32 RemoveUserSessions(Int32 userId)
    {
        if (userId <= 0) return 0;

        var count = 0;
        // Keys 在部分缓存实现中可能是实时视图，先复制快照再遍历
        foreach (var key in Cache.Keys.ToArray())
        {
            IDictionary<String, Object> session;
            if (Cache is MemoryCache mc)
            {
                // 只读已有缓存项，避免 GetDictionary 为已过期键或非会话缓存项新建空字典
                if (!mc.TryGetValue<IDictionary<String, Object>>(key, out session) || session == null) continue;
            }
            else
            {
                // Redis 等缓存以哈希结构保存会话
                session = Cache.GetDictionary<Object>(key);
            }

            if (session == null || !session.TryGetValue("userId", out var value) || value.ToInt() != userId) continue;

            count += Cache.Remove(key);
        }

        return count;
    }
}


/// <summary>可空字典。获取数据时如果指定键不存在可返回空而不是抛出异常</summary>
/// <typeparam name="TKey"></typeparam>
/// <typeparam name="TValue"></typeparam>
class NullableDictionary2<TKey, TValue> : ConcurrentDictionary<TKey, TValue>, IDictionary<TKey, TValue> where TKey : notnull
{
    /// <summary>实例化一个可空字典</summary>
    public NullableDictionary2() { }

    /// <summary>指定比较器实例化一个可空字典</summary>
    /// <param name="comparer"></param>
    public NullableDictionary2(IEqualityComparer<TKey> comparer) : base(comparer) { }

    /// <summary>实例化一个可空字典</summary>
    /// <param name="dic"></param>
    public NullableDictionary2(IDictionary<TKey, TValue> dic) : base(dic) { }

    /// <summary>实例化一个可空字典</summary>
    /// <param name="dic"></param>
    /// <param name="comparer"></param>
    public NullableDictionary2(IDictionary<TKey, TValue> dic, IEqualityComparer<TKey> comparer) : base(dic, comparer) { }

    /// <summary>获取 或 设置 数据</summary>
    /// <param name="item"></param>
    /// <returns></returns>
    public new TValue this[TKey item]
    {
        get
        {
            if (TryGetValue(item, out var v)) return v;

            return default!;
        }
        set
        {
            base[item] = value;
        }
    }
}