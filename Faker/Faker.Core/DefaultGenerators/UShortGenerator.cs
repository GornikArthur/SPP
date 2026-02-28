using Faker.Core.Shared;

namespace Faker.Core.DefaultGenerators;

public class UShortGenerator : IValueGenerator
{
    public object Generate(Type typeToGenerate, GeneratorContext context)
    {
        return (ushort)context.Random.Next(ushort.MinValue, ushort.MaxValue + 1);
    }

    public bool CanGenerate(Type type)
    {
        return type == typeof(ushort);
    }
}
