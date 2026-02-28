using Tracer.Core;
using Tracer.Serialization.Abstractions;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Tracer.Serialization.Yaml;

public class YamlTraceResultSerializer : ITraceResultSerializer
{
	public string Format => "yaml";

	public void Serialize(TraceResult traceResult, Stream to)
	{
		var serializer = new SerializerBuilder()
			.WithNamingConvention(CamelCaseNamingConvention.Instance)
			.Build();

		var dto = TraceResultDto.FromDomain(traceResult);
		using var writer = new StreamWriter(to);
		serializer.Serialize(writer, dto);
	}
}

public class TraceResultDto
{
	public List<ThreadTraceResultDto> Threads { get; set; } = new();

	public TraceResultDto() { }

	public static TraceResultDto FromDomain(TraceResult domain) =>
		new() { Threads = domain.Threads.Select(ThreadTraceResultDto.FromDomain).ToList() };
}

public class ThreadTraceResultDto
{
	public int ThreadId { get; set; }
	public long TimeMs { get; set; }
	public List<MethodTraceResultDto> Methods { get; set; } = new();

	public ThreadTraceResultDto() { }

	public static ThreadTraceResultDto FromDomain(ThreadTraceResult domain) =>
		new()
		{
			ThreadId = domain.ThreadId,
			TimeMs = domain.TimeMs,
			Methods = domain.Methods.Select(MethodTraceResultDto.FromDomain).ToList()
		};
}

public class MethodTraceResultDto
{
	public string MethodName { get; set; } = string.Empty;
	public string ClassName { get; set; } = string.Empty;
	public long TimeMs { get; set; }
	public List<MethodTraceResultDto> Methods { get; set; } = new();

	public MethodTraceResultDto() { }

	public static MethodTraceResultDto FromDomain(MethodTraceResult domain) =>
		new()
		{
			MethodName = domain.MethodName,
			ClassName = domain.ClassName,
			TimeMs = domain.TimeMs,
			Methods = domain.Methods.Select(FromDomain).ToList()
		};
}
