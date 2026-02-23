using System.Runtime.CompilerServices;
using Tracer.Core;

namespace Tracer.Tests.TestHelpers;

/// <summary>
/// Один метод без вложенности. Используется для проверки захвата имени/класса.
/// </summary>
public class SimpleClass
{
    private readonly ITracer _tracer;
    public SimpleClass(ITracer tracer) => _tracer = tracer;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void TracedMethod()
    {
        _tracer.StartTrace();
        Thread.Sleep(30);
        _tracer.StopTrace();
    }
}

/// <summary>
/// Внешний метод вызывает InnerClass.InnerMethod — для проверки иерархии.
/// </summary>
public class OuterClass
{
    private readonly ITracer _tracer;
    private readonly InnerClass _inner;

    public OuterClass(ITracer tracer)
    {
        _tracer = tracer;
        _inner = new InnerClass(tracer);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void OuterMethod()
    {
        _tracer.StartTrace();
        _inner.InnerMethod();
        _tracer.StopTrace();
    }
}

public class InnerClass
{
    private readonly ITracer _tracer;
    public InnerClass(ITracer tracer) => _tracer = tracer;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void InnerMethod()
    {
        _tracer.StartTrace();
        Thread.Sleep(20);
        _tracer.StopTrace();
    }
}

/// <summary>
/// Два последовательных корневых метода в одном потоке.
/// </summary>
public class MultiMethodClass
{
    private readonly ITracer _tracer;
    public MultiMethodClass(ITracer tracer) => _tracer = tracer;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void MethodA()
    {
        _tracer.StartTrace();
        Thread.Sleep(10);
        _tracer.StopTrace();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void MethodB()
    {
        _tracer.StartTrace();
        Thread.Sleep(10);
        _tracer.StopTrace();
    }
}

/// <summary>
/// Три уровня вложенности: Level1 → Level2 → Level3.
/// </summary>
public class DeepClass
{
    private readonly ITracer _tracer;
    public DeepClass(ITracer tracer) => _tracer = tracer;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Level1()
    {
        _tracer.StartTrace();
        Level2();
        _tracer.StopTrace();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Level2()
    {
        _tracer.StartTrace();
        Level3();
        _tracer.StopTrace();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Level3()
    {
        _tracer.StartTrace();
        Thread.Sleep(10);
        _tracer.StopTrace();
    }
}
