using Faker.Core.Shared;

namespace Faker.Core.DefaultGenerators;

public class ShortGenerator : IValueGenerator
{
    public object Generate(Type typeToGenerate, GeneratorContext context)
    {
        return (short)context.Random.Next(short.MinValue, short.MaxValue + 1);
    }

    public bool CanGenerate(Type type)
    {
        return type == typeof(short);
    }
}
