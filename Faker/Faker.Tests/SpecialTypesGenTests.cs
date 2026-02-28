using Faker.Core.Shared;

namespace Faker.Tests;

public class SpecialTypesGenTests
{
    private readonly IFaker _systemUnderTest = new Core.Faker();

    [Fact]
    public void Faker_Generate_DateTime()
    {
        var result = _systemUnderTest.Create<DateTime>();

        Assert.IsType<DateTime>(result);
    }

    [Fact]
    public void Faker_Generate_ListOfObjects()
    {
        var result = _systemUnderTest.Create<List<ClassAndStructGenTests.User>>();

        Assert.NotNull(result);
        Assert.NotEmpty(result);
        Assert.All(result, user =>
        {
            Assert.NotNull(user);
            Assert.NotNull(user.Name);
        });
    }
}
