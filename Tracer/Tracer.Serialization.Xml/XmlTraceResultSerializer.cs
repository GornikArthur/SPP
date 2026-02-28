using System.Xml.Serialization;
using Tracer.Core;
using Tracer.Serialization.Abstractions;

namespace Tracer.Serialization.Xml;

public class XmlTraceResultSerializer : ITraceResultSerializer
{
	public string Format => "xml";

	public void Serialize(TraceResult traceResult, Stream to)
	{
		var dto = TraceResultDto.FromDomain(traceResult);
		var serializer = new XmlSerializer(typeof(TraceResultDto));
		serializer.Serialize(to, dto);
	}
}


[XmlRoot("root")]
public class TraceResultDto
{
	[XmlElement("thread")]
	public List<ThreadTraceResultDto> Threads { get; set; } = new();

	public TraceResultDto() { }

	public static TraceResultDto FromDomain(TraceResult domain)
	{
		return new TraceResultDto
		{
			Threads = domain.Threads.Select(ThreadTraceResultDto.FromDomain).ToList()
		};
	}
}

public class ThreadTraceResultDto
{
	[XmlAttribute("id")]
	public int Id { get; set; }

	[XmlAttribute("time")]
	public string Time { get; set; }

	[XmlElement("method")]
	public List<MethodTraceResultDto> Methods { get; set; } = new();

	public ThreadTraceResultDto() { }

	public static ThreadTraceResultDto FromDomain(ThreadTraceResult domain)
	{
		return new ThreadTraceResultDto
		{
			Id = domain.ThreadId,
			Time = $"{domain.TimeMs}ms",
			Methods = domain.Methods.Select(MethodTraceResultDto.FromDomain).ToList()
		};
	}
}

public class MethodTraceResultDto
{
	[XmlAttribute("name")]
	public string Name { get; set; }

	[XmlAttribute("class")]
	public string ClassName { get; set; }

	[XmlAttribute("time")]
	public string Time { get; set; }

	[XmlElement("method")]
	public List<MethodTraceResultDto> Methods { get; set; } = new();

	public MethodTraceResultDto() { }

	public static MethodTraceResultDto FromDomain(MethodTraceResult domain)
	{
		return new MethodTraceResultDto
		{
			Name = domain.MethodName,
			ClassName = domain.ClassName,
			Time = $"{domain.TimeMs}ms",
			Methods = domain.Methods.Select(MethodTraceResultDto.FromDomain).ToList()
		};
	}
}