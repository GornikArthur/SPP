using System.Reflection;
using Tracer.Serialization.Abstractions;

namespace Tracer.Serialization;

public class PluginLoader
{
	public List<ITraceResultSerializer> LoadPlugins(string pluginDirectory)
	{
		var serializers = new List<ITraceResultSerializer>();

		if (!Directory.Exists(pluginDirectory))
			return serializers;

		var files = Directory.GetFiles(pluginDirectory, "*.dll");

		foreach (var file in files)
		{
			try
			{
				var assembly = Assembly.LoadFrom(file);
				var types = assembly.GetTypes()
					.Where(t => typeof(ITraceResultSerializer).IsAssignableFrom(t)
							 && !t.IsInterface
							 && !t.IsAbstract);

				foreach (var type in types)
				{
					if (Activator.CreateInstance(type) is ITraceResultSerializer serializer)
					{
						serializers.Add(serializer);
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error loading {file}: {ex.Message}");
			}
		}
		return serializers;
	}
}