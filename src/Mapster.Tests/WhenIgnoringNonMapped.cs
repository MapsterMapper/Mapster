using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using System;

namespace Mapster.Tests
{
    [TestClass]
    public class WhenIgnoringNonMapped
    {
        [TestMethod]
        public void Should_Ignore_Non_Mapped()
        {
            TypeAdapterConfig<SimplePoco, SimpleDto>.NewConfig()
                .Map(dest => dest.Id, src => src.Id)
                .RequireDestinationMemberSource(true)
                .IgnoreNonMapped(true)
                .Compile();

            var poco = new SimplePoco
            {
                Id = Guid.NewGuid(),
                Name1 = "Name1",
                Name2 = "Name2",
                Name3 = "Name3"
            };

            var dto = poco.Adapt<SimplePoco, SimpleDto>();

            dto.Id.ShouldBe(poco.Id);
            dto.Name1.ShouldBeNull();
            dto.Name2.ShouldBeNull();
            dto.Name3.ShouldBeNull();
        }

        [TestMethod]
        public void Should_Map_Nested_Member_When_Ignoring_Non_Mapped()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<NestedSource, NestedDestination>()
                .Map(d => d.Person!.FirstName, s => s.FirstName)
                .Map(d => d.Person!.Address!.City, s => s.City)
                .IgnoreNonMapped(true)
                .Compile();

            var src = new NestedSource { Id = 42, FirstName = "Ada", City = "London", Person = new NestedSourcePerson { LastName = "Lovelace" } };
            var dest = src.Adapt<NestedDestination>(config);

            dest.Id.ShouldBe(0);
            dest.Person.ShouldNotBeNull();
            dest.Person!.FirstName.ShouldBe("Ada");
            dest.Person.LastName.ShouldBeNull();
            dest.Person.Address.ShouldNotBeNull();
            dest.Person.Address!.City.ShouldBe("London");
        }

        [TestMethod]
        public void Should_Ignore_Nested_Member_When_Parent_Explicitly_Ignored_With_IgnoreNonMapped()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<NestedSource, NestedDestination>()
                .Map(d => d.Person!.FirstName, s => s.FirstName)
                .Ignore(d => d.Person!)
                .IgnoreNonMapped(true)
                .Compile();

            var src = new NestedSource { Id = 42, FirstName = "Ada", City = "London" };
            var dest = src.Adapt<NestedDestination>(config);

            dest.Id.ShouldBe(0);
            dest.Person.ShouldBeNull();
        }

        [TestMethod]
        public void Should_Satisfy_RequireDestinationMemberSource_For_Nested_Member_With_IgnoreNonMapped()
        {
            var config = new TypeAdapterConfig { RequireDestinationMemberSource = true };
            config.NewConfig<NestedSource, NestedDestination>()
                .Map(d => d.Person!.FirstName, s => s.FirstName)
                .IgnoreNonMapped(true)
                .Compile();

            var src = new NestedSource { Id = 42, FirstName = "Ada" };
            var dest = src.Adapt<NestedDestination>(config);

            dest.Id.ShouldBe(0);
            dest.Person.ShouldNotBeNull();
            dest.Person!.FirstName.ShouldBe("Ada");
            dest.Person.LastName.ShouldBeNull();
        }

        #region test classes
        public class SimplePoco
        {
            public Guid Id { get; set; }
            public string Name1 { get; set; }
            public string Name2 { get; set; }
            public string Name3 { get; set; }
        }

        public class SimpleDto
        {
            public Guid Id { get; set; }
            public string Name1 { get; set; }
            public string Name2 { get; set; }
            public string Name3 { get; set; }
        }

        public class NestedSourcePerson
        {
            public string? LastName { get; set; }
        }

        public class NestedSource
        {
            public int Id { get; set; }
            public string FirstName { get; set; } = "";
            public string City { get; set; } = "";
            public NestedSourcePerson? Person { get; set; }
        }

        public class NestedDestinationAddress
        {
            public string? City { get; set; }
            public string? Zip { get; set; }
        }

        public class NestedDestinationPerson
        {
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
            public NestedDestinationAddress? Address { get; set; }
        }

        public class NestedDestination
        {
            public int Id { get; set; }
            public NestedDestinationPerson? Person { get; set; }
        }
        #endregion
    }
}
