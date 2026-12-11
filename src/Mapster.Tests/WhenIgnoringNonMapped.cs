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
        public void Ignore_Non_Map_CorrectWork_With_DeepDestinationProperty_Mapping()
        {
            var config = new TypeAdapterConfig();
                        
            config.NewConfig<SrcData, DestWorld>()
                .Map(dest => dest.Hello.Data, src => src.Data)
                .IgnoreNonMapped(true);

            var src = new SrcData { Id = 42, Data = "Hello" };

            var result = src.Adapt<SrcData, DestWorld>(config);

            result.Id.ShouldBe(default);
            result.Hello.ShouldNotBeNull();
            result.Hello.Data.ShouldBe("Hello");
        }

        #region test classes

        public class DestWorld
        {
            public int Id { get; set; }

            public Hello Hello { get; set; }
        }

        public class SrcData
        {
            public int Id { get; set; }

            public string Data { get; set; }
        }

        public class Hello
        {
            public string Id2 { get; set; }
            public string Data { get; set; }
        }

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
        #endregion
    }
}
