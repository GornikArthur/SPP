using Faker.Core.Shared;

namespace Faker.Tests;

public class BasicTypesGenTests
{
    private readonly IFaker _systemUnderTest = new Core.Faker();

    [Fact]
    public void Faker_Generate_AllBasicTypes()
    {
        Assert.IsType<bool>(_systemUnderTest.Create<bool>());
        Assert.IsType<byte>(_systemUnderTest.Create<byte>());
        Assert.IsType<sbyte>(_systemUnderTest.Create<sbyte>());
        Assert.IsType<char>(_systemUnderTest.Create<char>());
        Assert.IsType<short>(_systemUnderTest.Create<short>());
        Assert.IsType<ushort>(_systemUnderTest.Create<ushort>());
        Assert.IsType<int>(_systemUnderTest.Create<int>());
        Assert.IsType<uint>(_systemUnderTest.Create<uint>());
        Assert.IsType<long>(_systemUnderTest.Create<long>());
        Assert.IsType<ulong>(_systemUnderTest.Create<ulong>());
        Assert.IsType<float>(_systemUnderTest.Create<float>());
        Assert.IsType<double>(_systemUnderTest.Create<double>());
        Assert.IsType<decimal>(_systemUnderTest.Create<decimal>());
        Assert.IsType<string>(_systemUnderTest.Create<string>());
    }
}
