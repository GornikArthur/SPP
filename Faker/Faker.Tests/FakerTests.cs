using Faker.Core;
using Faker.Core.Shared;

namespace Faker.Tests;

public class FakerTests
{
    #region Assets for testing

    public class Foo
    {
        public string City { get; set; }
        public int Population;
    }

    public class CityGenerator : IValueGenerator
    {
        public object Generate(Type typeToGenerate, GeneratorContext context)
        {
            return "Grodno";
        }

        public bool CanGenerate(Type type)
        {
            return type == typeof(string);
        }
    }

    public class PopulationGenerator : IValueGenerator
    {
        public object Generate(Type typeToGenerate, GeneratorContext context)
        {
            return context.Random.Next(1000, 1000000);
        }

        public bool CanGenerate(Type type)
        {
            return type == typeof(int);
        }
    }

    public class Person
    {
        public string Name { get; }

        public Person(string name)
        {
            Name = name;
        }
    }

    public class NameGenerator : IValueGenerator
    {
        public object Generate(Type typeToGenerate, GeneratorContext context)
        {
            return "Andrei Karas";
        }

        public bool CanGenerate(Type type)
        {
            return type == typeof(string);
        }
    }

    #endregion

    [Fact]
    public void Faker_CustomGenerator_FillsPropertyAndField()
    {
        var config = new FakerConfig();
        config.Add<Foo, string, CityGenerator>(foo => foo.City);
        config.Add<Foo, int, PopulationGenerator>(foo => foo.Population);
        var faker = new Core.Faker(config);

        var foo = faker.Create<Foo>();

        Assert.Equal("Grodno", foo.City);
        Assert.InRange(foo.Population, 1000, 1000000 - 1);
    }

    [Fact]
    public void Faker_CustomGenerator_WorksWithImmutableConstructorParam()
    {
        var config = new FakerConfig();
        config.Add<Person, string, NameGenerator>(p => p.Name);
        var faker = new Core.Faker(config);

        var person = faker.Create<Person>();

        Assert.Equal("Andrei Karas", person.Name);
    }
}
