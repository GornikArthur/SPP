using Tracer.Core;
using Tracer.Serialization;

namespace Tracer.Example;

class Program
{
	static void Main()
	{
		ITracer tracer = new Core.Tracer();
		var foo = new Foo(tracer);

		Thread t1 = new Thread(() => foo.MyMethod());
		t1.Start();
		t1.Join();

		var result = tracer.GetTraceResult();

		var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Plugins");
		var loader = new PluginLoader();
		var serializers = loader.LoadPlugins(path);

		if (!serializers.Any())
		{
			Console.WriteLine($"No plugins found in {path}. Make sure to build Tracer.Serialization.sln and copy DLLs.");
		}

		foreach (var serializer in serializers)
		{
			var fileName = $"result.{serializer.Format}";
			using var file = File.Create(fileName);
			serializer.Serialize(result, file);
			Console.WriteLine($"Saved: {fileName}");
		}
	}
}

public class Foo
{
	private readonly ITracer _tracer;
	private readonly Bar _bar;
	public Foo(ITracer tracer) { _tracer = tracer; _bar = new Bar(_tracer); }
	public void MyMethod()
	{
		_tracer.StartTrace();
		Thread.Sleep(100);
		_bar.InnerMethod();
		_tracer.StopTrace();
	}
}
public class Bar
{
	private readonly ITracer _tracer;
	public Bar(ITracer tracer) { _tracer = tracer; }
	public void InnerMethod() { _tracer.StartTrace(); Thread.Sleep(50); _tracer.StopTrace(); }
}