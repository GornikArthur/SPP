using Faker.Core.Shared;

namespace Faker.Core.DefaultGenerators;

public class ULongGenerator : IValueGenerator
{
    public object Generate(Type typeToGenerate, GeneratorContext context)
    {
        byte[] buffer = new byte[8];
        context.Random.NextBytes(buffer);
        return BitConverter.ToUInt64(buffer, 0);
    }

    public bool CanGenerate(Type type)
    {
        return type == typeof(ulong);
    }
}
