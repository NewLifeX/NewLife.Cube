using System.Reflection;
using System.Runtime.CompilerServices;
using NewLife.Reflection;

namespace NewLife.Cube;

/// <summary>程序集元数据本地化助手</summary>
/// <remarks>
/// 组件词表由源生成器写入模块初始化器，只有执行过组件代码的程序集才会注册。
/// 服务器信息页只反射读取程序集特性，未执行过代码的组件（如仅随包引用的 Office、MySQL 驱动）
/// 词表尚未注册，直接调用 <c>L.T(AssemblyTitle/Description)</c> 会回退英文源文。
/// 这里在展示前显式触发一次模块初始化，确保界面按当前语言显示标题与描述。
/// </remarks>
public static class AssemblyLocalizationHelper
{
    /// <summary>确保指定程序集的多语言词表已经注册</summary>
    /// <param name="assembly">目标程序集</param>
    public static void EnsureLocalization(Assembly? assembly)
    {
        if (assembly == null || assembly.IsDynamic) return;

        try
        {
            // 只处理由源生成器生成词表的程序集，避免触发无关组件的模块初始化
            if (assembly.GetType("NewLife.LocalizationTable") == null) return;

            RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);
        }
        catch
        {
            // 词表注册失败不影响页面展示，译文缺失时回退源文
        }
    }

    /// <summary>确保指定程序集集合的多语言词表已经注册</summary>
    /// <param name="assemblies">目标程序集集合</param>
    public static void EnsureLocalization(IEnumerable<AssemblyX>? assemblies)
    {
        if (assemblies == null) return;

        foreach (var item in assemblies) EnsureLocalization(item?.Asm);
    }
}
