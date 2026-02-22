using System.Collections.Concurrent;
using System.Diagnostics;

namespace Tracer.Core;

public interface ITracer
{
	void StartTrace();
	void StopTrace();
	TraceResult GetTraceResult();
}

public class Tracer : ITracer
{
	private readonly ConcurrentDictionary<int, ThreadTraceBuilder> _threads = new();

	public void StartTrace()
	{
		var threadId = Environment.CurrentManagedThreadId;
		var builder = _threads.GetOrAdd(threadId, id => new ThreadTraceBuilder(id));

		var stackTrace = new StackTrace(1, false);
		var frame = stackTrace.GetFrame(0);
		var method = frame?.GetMethod();

		if (method != null)
		{
			builder.StartMethod(method.Name, method.DeclaringType?.Name ?? "Unknown");
		}
	}

	public void StopTrace()
	{
		var threadId = Environment.CurrentManagedThreadId;
		if (_threads.TryGetValue(threadId, out var builder))
		{
			builder.StopMethod();
		}
	}

	public TraceResult GetTraceResult()
	{
		var results = _threads.Values.Select(t => t.GetResult());
		return new TraceResult(results);
	}
}
internal class ThreadTraceBuilder
{
	private readonly int _threadId;
	private readonly Stack<MethodTraceBuilder> _stack = new();
	private readonly List<MethodTraceBuilder> _rootMethods = new();

	public ThreadTraceBuilder(int threadId) => _threadId = threadId;

	public void StartMethod(string name, string className)
	{
		var method = new MethodTraceBuilder(name, className);
		if (_stack.Count > 0)
		{
			_stack.Peek().AddChild(method);
		}
		else
		{
			_rootMethods.Add(method);
		}
		_stack.Push(method);
		method.Start();
	}

	public void StopMethod()
	{
		if (_stack.Count > 0)
		{
			var method = _stack.Pop();
			method.Stop();
		}
	}

	public ThreadTraceResult GetResult()
	{
		long totalTime = 0;
		var rootResults = new List<MethodTraceResult>();

		foreach (var root in _rootMethods)
		{
			totalTime += root.ElapsedMs;
			rootResults.Add(root.ToResult());
		}

		return new ThreadTraceResult(_threadId, totalTime, rootResults);
	}
}

internal class MethodTraceBuilder
{
	private readonly string _name;
	private readonly string _class;
	private readonly Stopwatch _sw = new();
	private readonly List<MethodTraceBuilder> _children = new();

	public long ElapsedMs => _sw.ElapsedMilliseconds;

	public MethodTraceBuilder(string name, string className)
	{
		_name = name;
		_class = className;
	}

	public void Start() => _sw.Start();
	public void Stop() => _sw.Stop();
	public void AddChild(MethodTraceBuilder child) => _children.Add(child);

	public MethodTraceResult ToResult()
	{
		var childrenResults = _children.Select(c => c.ToResult()).ToList();
		return new MethodTraceResult(_name, _class, ElapsedMs, childrenResults);
	}
}