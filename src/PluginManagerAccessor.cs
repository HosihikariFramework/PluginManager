namespace Hosihikari;

/// <summary>
/// 把管理器借给载体组件：组件从载体服务里取它读 <see cref="Manager"/>（FX-0068）。
/// 核心在容器建成之前注册单例，构造后绑定、停止或换代时清空；没有它组件照常启动。
/// </summary>
public sealed class PluginManagerAccessor
{
    /// <summary>当前这次启动的管理器；启动收尾后为 <see langword="null"/>。</summary>
    public PluginManager? Manager { get; internal set; }
}
