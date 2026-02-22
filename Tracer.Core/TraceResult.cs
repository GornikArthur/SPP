using System.Collections.Concurrent;

namespace Tracer.Core;
public class MethodTraceResult
{
	public string MethodName { get; }
	public string ClassName { get; }
	public long TimeMs { get; }
	public IReadOnlyList<MethodTraceResult> Methods { get; }

	public MethodTraceResult(string methodName, string className, long timeMs, List<MethodTraceResult> methods)
	{
		MethodName = methodName;
		ClassName = className;
		TimeMs = timeMs;
		Methods = methods.AsReadOnly();
	}
}

public class ThreadTraceResult
{
	public int ThreadId { get; }
	public long TimeMs { get; }
	public IReadOnlyList<MethodTraceResult> Methods { get; }

	public ThreadTraceResult(int threadId, long timeMs, List<MethodTraceResult> methods)
	{
		ThreadId = threadId;
		TimeMs = timeMs;
		Methods = methods.AsReadOnly();
	}
}
public class TraceResult
{
	public IReadOnlyList<ThreadTraceResult> Threads { get; }

	public TraceResult(IEnumerable<ThreadTraceResult> threads)
	{
		Threads = threads.ToList().AsReadOnly();
	}
}