using Hosihikari;
using Hosihikari.Bindings;
using Microsoft.Extensions.Logging;

[assembly: EntryPoint<Foo.FooPlugin>]

namespace Foo;

public sealed class FooPlugin : IPlugin
{
    private IPluginContext? _context;

    public ValueTask OnLoad(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;
        context.Logger.LogInformation("OnLoad  package={Package}", context.PackageDirectory);

        // 取载体对象是自愿的逃生舱（FX-0019）。能转型成功，说明绑定程序集的身份也走共享层。
        var seen = context.CarrierServices.GetService(typeof(ICarrierInfo)) is ICarrierInfo carrier
            ? carrier.Describe()
            : "取不到";

        File.WriteAllText(Path.Combine(context.DataDirectory, "carrier.txt"), seen);

        // 以契约类型为键登记自己，给别的插件取（FX-0027）。IPlugin 来自共享层，
        // 所以两个 ALC 看到的是同一个类型对象。
        context.PluginServices.Register<IPlugin>(this);

        // 探针：Foo 这边的 Lib 是哪一份（FX-0026）。
        var lib = typeof(Lib.Marker).Assembly;
        File.WriteAllText(
            Path.Combine(context.DataDirectory, "lib.txt"),
            $"{lib.Location} | {System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(lib)?.Name}"
        );

        // 配置按「包内默认 → 包外覆盖」叠好交过来（FX-0018）。
        File.WriteAllText(
            Path.Combine(context.DataDirectory, "greeting.txt"),
            context.Configuration["greeting"] ?? "（没有）"
        );

        // 一个 handler 故意抛，另一个照常收到 —— 隔离到 handler（FX-0014）。
        // 追加写：钩子里的试探与启用后的 "ping" 各留一行，覆盖写就看不出前一条来没来过。
        context.Events.Subscribe<string>(_ => throw new InvalidOperationException("故意抛出"));
        context.Events.Subscribe<string>(payload =>
            File.AppendAllText(Path.Combine(context.DataDirectory, "heard.txt"), payload + "\n")
        );

        // 调度器跑在线程池上（FX-0007）。
        context.Scheduler.ScheduleOnce(
            TimeSpan.FromMilliseconds(50),
            () => File.WriteAllText(Path.Combine(context.DataDirectory, "scheduled.txt"), "ran")
        );

        // 闸门此时还关着（FX-0035），而且整个载入期间没人会开它：这一条必然被挡下。
        // 追加写让它和启用之后那些行并存，断言据它的缺席判定。
        context.Events.Publish("during-load");

        // 这两个句柄**故意不保存、不退订**：框架应当在卸载时自己收回（FX-0004）。
        return ValueTask.CompletedTask;
    }

    public ValueTask<PluginHookResult> OnEnable(CancellationToken cancellationToken)
    {
        Console.WriteLine("[Foo] OnEnable");
        // 闸门要到本方法返回之后才开（FX-0035）：这一条通常被挡下，但那是竞态；
        // 真漏进来的时候也必须排在后面那条 "ping" 之前。
        _context?.Events.Publish("during-enable");
        return ValueTask.FromResult(PluginHookResult.Allow());
    }

    public ValueTask<PluginHookResult> OnDisable(CancellationToken cancellationToken)
    {
        Console.WriteLine("[Foo] OnDisable");
        return ValueTask.FromResult(PluginHookResult.Allow());
    }

    public ValueTask OnUnload(CancellationToken cancellationToken)
    {
        Console.WriteLine("[Foo] OnUnload");
        return ValueTask.CompletedTask;
    }
}
