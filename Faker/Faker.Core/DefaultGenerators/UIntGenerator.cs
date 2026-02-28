using Faker.Core.Shared;

namespace Faker.Core.DefaultGenerators;

public class UIntGenerator : IValueGenerator
{
    public object Generate(Type typeToGenerate, GeneratorContext context)
    {
        byte[] buffer = new byte[4];
        context.Random.NextBytes(buffer);
        return BitConverter.ToUInt32(buffer, 0);
    }

    public bool CanGenerate(Type type)
    {
        return type == typeof(uint);
    }
}
