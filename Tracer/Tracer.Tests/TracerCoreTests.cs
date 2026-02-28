using System.Text;
using System.Text.Json;
using Tracer.Core;
using Tracer.Serialization.Json;
using Tracer.Tests.TestHelpers;
using Xunit;

namespace Tracer.Tests;

public class TracerCoreTests
{
    [Fact]
    public void NestedMethods_ProducesCorrectHierarchy()
    {
        ITracer tracer = new Tracer.Core.Tracer();
        new OuterClass(tracer).OuterMethod();

        var result = tracer.GetTraceResult();
        var root = result.Threads[0].Methods[0];

        Assert.Equal("OuterMethod", root.MethodName);
        Assert.Equal("OuterClass", root.ClassName);
        Assert.Single(root.Methods);
        Assert.Equal("InnerMethod", root.Methods[0].MethodName);
        Assert.Equal("InnerClass", root.Methods[0].ClassName);
    }

    [Fact]
    public void SingleMethod_TimeMsReflectsSleep()
    {
        ITracer tracer = new Tracer.Core.Tracer();
        new SimpleClass(tracer).TracedMethod(); // Sleep(30)

        var timeMs = tracer.GetTraceResult().Threads[0].Methods[0].TimeMs;

        Assert.True(timeMs >= 20, $"Expected >= 20 ms, got {timeMs}");
    }

    [Fact]
    public void MultipleSequentialMethods_ProducesMultipleRootMethods()
    {
        ITracer tracer = new Tracer.Core.Tracer();
        var obj = new MultiMethodClass(tracer);
        obj.MethodA();
        obj.MethodB();

        var thread = tracer.GetTraceResult().Threads[0];

        Assert.Equal(2, thread.Methods.Count);
        Assert.Equal("MethodA", thread.Methods[0].MethodName);
        Assert.Equal("MethodB", thread.Methods[1].MethodName);
    }

    [Fact]
    public void MultipleThreads_ProducesSeparateThreadResults()
    {
        ITracer tracer = new Tracer.Core.Tracer();

        var t1 = new Thread(() => new SimpleClass(tracer).TracedMethod());
        var t2 = new Thread(() => new SimpleClass(tracer).TracedMethod());
        t1.Start(); t2.Start();
        t1.Join();  t2.Join();

        var result = tracer.GetTraceResult();

        Assert.Equal(2, result.Threads.Count);
        Assert.All(result.Threads, t => Assert.Equal("TracedMethod", t.Methods[0].MethodName));
    }

    [Fact]
    public void Serialize_ContainsExpectedFields()
    {
        var json = SerializeToJson(MakeTraceResult("TestMethod", "TestClass", 42));
        using var doc = JsonDocument.Parse(json);

        var method = doc.RootElement
            .GetProperty("Threads")[0]
            .GetProperty("Methods")[0];

        Assert.Equal("TestMethod", method.GetProperty("MethodName").GetString());
        Assert.Equal("TestClass",  method.GetProperty("ClassName").GetString());
        Assert.Equal(42,           method.GetProperty("TimeMs").GetInt64());
    }

    // ── вспомогательные методы для теста сериализации ─────────────────────

    private static TraceResult MakeTraceResult(string methodName, string className, long timeMs)
    {
        var method = new MethodTraceResult(methodName, className, timeMs, new List<MethodTraceResult>());
        var thread = new ThreadTraceResult(1, timeMs, new List<MethodTraceResult> { method });
        return new TraceResult(new[] { thread });
    }

    private static string SerializeToJson(TraceResult result)
    {
        using var ms = new MemoryStream();
        new JsonTraceResultSerializer().Serialize(result, ms);
        return Encoding.UTF8.GetString(ms.ToArray());
    }
}
