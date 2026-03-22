using Faker.Core.Shared;

namespace Faker.Tests;

public class ClassAndStructGenTests
{
    private readonly IFaker _systemUnderTest = new Core.Faker();

    #region Assets for tests

    public class User
    {
        public string Name { get; set; }
        public int Age { get; set; }
    }

    public class ManyConstuctorsClass
    {
        public string Name { get; set; }
        public int Age { get; set; }
        public int Salary { get; set; }

        public ManyConstuctorsClass()
        {
            Name = "damn don sheesh don baza don uff grrrra brrraa skja";
            Age = default;
            Salary = default;
        }

        public ManyConstuctorsClass(string name)
        {
            Name = name;
        }

        public ManyConstuctorsClass(string name, int age)
        {
            Name = name;
            Age = age;
        }

        public ManyConstuctorsClass(string name, int age, int salary)
        {
            Name = name;
            Age = age;
            Salary = salary;
        }
    }

    public class PrivateContructorClass
    {
        public string Name { get; set; }
        public int Age { get; set; }

        private PrivateContructorClass(string name, int age)
        {
            Name = name;
            Age = age;
        }
    }

    public struct StructToTest
    {
        public long FieldToFill { get; }
        public string Label { get; set; }

        public StructToTest(long fieldToFill)
        {
            FieldToFill = fieldToFill;
        }
    }

    //cyclic dependency
    public class A
    {
        public B B { get; set; }
    }

    public class B
    {
        public C C { get; set; }
    }

    public class C
    {
        public A A { get; set; }
    }

    #endregion


    class MyClass
    {
		private int a = 5;
		private MyClass()
        {
        
        }
    }


            
    [Fact]
    public void Faker_Generate_ClassWithFieldsAndProperties()
    {

        MyClass inst = (MyClass)Activator.CreateInstance(typeof(MyClass));
		Assert.NotNull(inst);

		var user = _systemUnderTest.Create<User>();

        Assert.NotNull(user);
        Assert.NotNull(user.Name);
        Assert.InRange(user.Age, 1, int.MaxValue);
    }

    [Fact]
    public void Faker_Generate_ClassWithManyConstructors_PrefersMaxParams()
    {
        var user = _systemUnderTest.Create<ManyConstuctorsClass>();

        Assert.NotNull(user);
        Assert.NotNull(user.Name);
        Assert.True(user.Age != default);
        Assert.True(user.Salary != default);
    }

    [Fact]
    public void Faker_Generate_ClassWithPrivateConstructor()
    {
        var user = _systemUnderTest.Create<PrivateContructorClass>();

        Assert.NotNull(user);
        Assert.NotNull(user.Name);
        Assert.True(user.Age != default);
    }

    [Fact]
    public void Faker_Generate_Struct()
    {
        var result = _systemUnderTest.Create<StructToTest>();

        Assert.IsType<StructToTest>(result);
        Assert.True(result.FieldToFill != default);
        Assert.NotNull(result.Label);
    }

    [Fact]
    public void Faker_Generate_CyclicDependency_BreaksCycle()
    {
        var a = _systemUnderTest.Create<A>();

        Assert.NotNull(a.B);
        Assert.NotNull(a.B.C);
        Assert.Null(a.B.C.A);
    }
}
