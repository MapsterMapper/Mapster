using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Mapster.Tests
{

    [TestClass]
    public class WhenExplicitMappingRequired
    {
        [TestCleanup]
        public void TestCleanup()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = false;
            TypeAdapterConfig.GlobalSettings.RequireExplicitMappingPrimitive = false;
            TypeAdapterConfig.GlobalSettings.Clear();
        }


        [TestMethod]
        public void Unmapped_Classes_Should_Throw()
        {
            try
            {
                //compile first to prevent type initialize exception
                TypeAdapterConfig<SimplePoco, SimpleDto>.NewConfig().Compile();

                TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = true;
                TypeAdapterConfig<SimplePoco, SimpleDto>.Clear();

                var simplePoco = new SimplePoco {Id = Guid.NewGuid(), Name = "TestName"};

                TypeAdapter.Adapt<SimpleDto>(simplePoco);
                Assert.Fail();
            }
            catch (InvalidOperationException ex)
            {
                ex.Message.ShouldContain("SimplePoco");
                ex.Message.ShouldContain("SimpleDto");
            }
        }

        [TestMethod]
        public void Mapped_Classes_Succeed_With_Mapped_Enum()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = true;
            TypeAdapterConfig<SimpleEnumPoco, SimpleDto>.NewConfig();

            var simpleEnumPoco = new SimpleEnumPoco {Id = Guid.NewGuid(), Name = NameEnum.Martha};

            var simpleDto = TypeAdapter.Adapt<SimpleEnumPoco, SimpleDto>(simpleEnumPoco);

            simpleDto.Name.ShouldBe(simpleEnumPoco.Name.ToString());
        }

        [TestMethod]
        public void Mapped_Classes_With_Mapped_Enum_Compiles()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = true;
            TypeAdapterConfig<SimpleEnumPoco, SimpleDto>.NewConfig();

            TypeAdapterConfig.GlobalSettings.Compile();

            var simpleEnumPoco = new SimpleEnumPoco {Id = Guid.NewGuid(), Name = NameEnum.Martha};
            var simpleDto = TypeAdapter.Adapt<SimpleEnumPoco, SimpleDto>(simpleEnumPoco);

            simpleDto.Name.ShouldBe(simpleEnumPoco.Name.ToString());
        }

        [TestMethod]
        public void Mapped_Classes_Succeed()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = true;

            TypeAdapterConfig<SimplePoco, SimpleDto>.NewConfig();

            var simplePoco = new SimplePoco {Id = Guid.NewGuid(), Name = "TestName"};

            var simpleDto = TypeAdapter.Adapt<SimplePoco, SimpleDto>(simplePoco);

            simpleDto.Name.ShouldBe(simplePoco.Name);
        }

        [TestMethod]
        public void Mapped_List_Of_Classes_Succeed()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = true;

            TypeAdapterConfig<SimplePoco, SimpleDto>.NewConfig();

            var simplePocos = new[]
            {
                new SimplePoco {Id = Guid.NewGuid(), Name = "TestName"},
                new SimplePoco {Id = Guid.NewGuid(), Name = "TestName"}
            };

            var simpleDtos = TypeAdapter.Adapt<SimplePoco[], List<SimpleDto>>(simplePocos);

            simpleDtos[0].Name.ShouldBe(simplePocos[0].Name);
        }

        [TestMethod]
        public void Mapped_Classes_Succeed_With_Child_Mapping()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = true;

            TypeAdapterConfig<CollectionPoco, CollectionDto>.NewConfig();
            TypeAdapterConfig<ChildPoco, ChildDto>.NewConfig();

            var collectionPoco = new CollectionPoco {Id = Guid.NewGuid(), Name = "TestName", Children = new List<ChildPoco>()};

            var collectionDto = TypeAdapter.Adapt<CollectionPoco, CollectionDto>(collectionPoco);

            collectionDto.Name.ShouldBe(collectionPoco.Name);
        }

        [TestMethod]
        public void Mapped_Classes_Succeed_When_List_To_IList_Is_Mapped()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMapping = true;

            TypeAdapterConfig<SimplePoco, SimpleDto>.NewConfig();

            var simplePoco = new List<SimplePoco>
            {
                new SimplePoco {Id = Guid.NewGuid(), Name = "TestName"},
                new SimplePoco {Id = Guid.NewGuid(), Name = "TestName2"}
            };

            var results = TypeAdapter.Adapt<IList<SimpleDto>>(simplePoco);

            results.Count.ShouldBe(2);
        }

        [TestMethod]
        public void UnmappedChildPocoShouldFailed()
        {
            var config = new TypeAdapterConfig {RequireExplicitMapping = true};
            var setter = config.NewConfig<CollectionPoco, CollectionDto>();
            Should.Throw<CompileException>(() => setter.Compile()); // Should fail here
        }

        [TestMethod]
        public void RequireExplicitMappingPrimitiveWork()
        {
            TypeAdapterConfig.GlobalSettings.RequireExplicitMappingPrimitive = true;

            TypeAdapterConfig<Source783, Destination783>.NewConfig();

            Should.Throw<CompileException>(() => 
            {
                TypeAdapterConfig.GlobalSettings.Compile(); // throw CompileException
            });

            byte byteSource = 10;

            byteSource.Adapt<byte>(); // Should work when the type is mapped to itself

            Should.Throw<CompileException>(() =>
            {
                byteSource.Adapt<int>();  // throw CompileException, Do not map to another primitive type without registering the configuration
            });

            Should.NotThrow(() =>
            {
                TypeAdapterConfig<byte, int>.NewConfig(); 

                byteSource.Adapt<int>();  // Not throw CompileException when config is registering
            });

            Should.NotThrow(() =>
            {
                TypeAdapterConfig<Source783, Destination783>.NewConfig()
                    .Map(dest=> dest.MyProperty, src=> int.Parse(src.MyProperty)); 
                // it work works because int.Parse return Type Int. Type is mapped to itself (int -> int) without config.

                var sourceMapconfig = new Source783() { MyProperty = "128" };
                var resultMapconfig = sourceMapconfig.Adapt<Destination783>();

                resultMapconfig.MyProperty.ShouldBe(128);
            });

        }

        [TestMethod]
        [DataRow(true, false)]
        [DataRow(false, true)]
        public void Self_Referencing_Collection_Should_Compile(bool explicitMapping, bool explicitMappingPrimitive)
        {
            // https://github.com/MapsterMapper/Mapster/issues/571
            var config = new TypeAdapterConfig
            {
                RequireExplicitMapping = explicitMapping,
                RequireExplicitMappingPrimitive = explicitMappingPrimitive
            };
            config.NewConfig<Source571, Destination571>();

            config.Compile();

            var source = new Source571 { Id = 1, Inner = new[] { new Source571 { Id = 2, Inner = new[] { new Source571 { Id = 3 } } } } };
            var result = source.Adapt<Destination571>(config);

            result.Id.ShouldBe(1);
            result.Inner[0].Id.ShouldBe(2);
            result.Inner[0].Inner[0].Id.ShouldBe(3);
        }

        [TestMethod]
        public void Self_Referencing_Class_Should_Map_To_Target()
        {
            var config = new TypeAdapterConfig { RequireExplicitMapping = true };
            config.NewConfig<Source571, Destination571>();

            var destination = new Destination571 { Id = 10, Next = new Destination571 { Id = 20 } };
            var next = destination.Next;
            new Source571 { Id = 1, Next = new Source571 { Id = 2, Next = new Source571 { Id = 3 } } }.Adapt(destination, config);

            destination.Id.ShouldBe(1);
            destination.Next.ShouldBeSameAs(next);
            destination.Next.Id.ShouldBe(2);
            destination.Next.Next.Id.ShouldBe(3);
        }

        [TestMethod]
        public void Self_Referencing_Class_With_Fork_Should_Compile()
        {
            var config = new TypeAdapterConfig { RequireExplicitMapping = true };
            config.NewConfig<Source571, Destination571>()
                .Fork(forked => forked.ForType<Source571, Destination571>().Map(dest => dest.Id, src => src.Id * 10));

            config.Compile();

            var result = new Source571 { Id = 1, Next = new Source571 { Id = 2 } }.Adapt<Destination571>(config);

            result.Id.ShouldBe(10);
            result.Next.Id.ShouldBe(20);
        }

        [TestMethod]
        public void Mutually_Recursive_Classes_Should_Require_Both_Mappings()
        {
            var config = new TypeAdapterConfig { RequireExplicitMapping = true };
            config.NewConfig<ParentPoco571, ParentDto571>();
            Should.Throw<CompileException>(() => config.Compile());

            config.NewConfig<ChildPoco571, ChildDto571>();
            config.Compile();

            var parent = new ParentPoco571 { Children = { new ChildPoco571 { Parents = { new ParentPoco571() } } } };
            var result = parent.Adapt<ParentDto571>(config);

            result.Children[0].Parents.Count.ShouldBe(1);
        }

        #region TestClasses
        
        public class Source783
        {
            public string MyProperty { get; set; } = "";
        }

        public class Destination783
        {
            public int MyProperty { get; set; }
        }

        public enum NameEnum
        {
            Billy = 0,
            Martha = 1,
            Marcus = 2
        }

        public class SimpleEnumPoco
        {
            public Guid Id { get; set; }
            public NameEnum Name { get; set; }
        }

        public class SimplePoco
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
        }

        public class SimpleDto
        {
            public Guid Id { get; set; }
            public string Name { get; internal set; }
        }

        public class ChildPoco
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
        }

        public class ChildDto
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
        }

        public class CollectionPoco
        {
            public Guid Id { get; set; }
            public string Name { get; set; }

            public List<ChildPoco> Children { get; set; }
        }

        public class CollectionDto
        {
            public Guid Id { get; set; }
            public string Name { get; set; }

            public IReadOnlyList<ChildDto> Children { get; internal set; }
        }

        public class Source571
        {
            public int Id { get; set; }
            public Source571 Next { get; set; }
            public Source571[] Inner { get; set; }
        }

        public class Destination571
        {
            public int Id { get; set; }
            public Destination571 Next { get; set; }
            public Destination571[] Inner { get; set; }
        }

        public class ParentPoco571
        {
            public List<ChildPoco571> Children { get; set; } = new();
        }

        public class ChildPoco571
        {
            public List<ParentPoco571> Parents { get; set; } = new();
        }

        public class ParentDto571
        {
            public List<ChildDto571> Children { get; set; }
        }

        public class ChildDto571
        {
            public List<ParentDto571> Parents { get; set; }
        }
        #endregion

    }
}
