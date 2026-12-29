using Mapster.Models;
using Mapster.TypeAdapterConfigs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using static Mapster.Tests.WhenAddedTypeAdapterConfigBuilders;


namespace Mapster.Tests
{
    [TestClass]
    public class WhenAddedFrozenTypeAdapterConfig
    {
        [TestCleanup]
        public void CleanUp()
        {
            var config = typeof(FrozenGlobalConfig).GetField(nameof(FrozenGlobalConfig.GlobalSettings));
            config!.SetValue(null, new FrozenTypeAdapterConfig());

            var snapshot = typeof(FrozenGlobalConfig).GetField(nameof(FrozenGlobalConfig.Snapshot));
            snapshot!.SetValue(null, null);
        }


        [TestMethod]
        public void GlobalFrozenConfigInit()
        {
            FrozenGlobalConfig.Init(out var snapshot, init =>
            {
                init.Compiler("add compiler", MapsterGlobalConfig.GlobalSettings.Compiler);
                init.NewConfig<ForBuilderSrc, ForBuilderDest>(s =>
                 {
                     s.Map(dest => dest.NameProxy, src => src.Name);
                     s.Map(dest => dest.AddressProxy, src => src.Address);
                 });
            });

            FrozenGlobalConfig.Snapshot.ShouldNotBeNull();

            object.ReferenceEquals(FrozenGlobalConfig.Snapshot, snapshot).ShouldBeTrue();
        }

        [TestMethod]
        public void GlobalFrozenConfig_ScanBuilderCreateConfig()
        {
            var applyBuilders = new List<IRegisterBuilder>()
            { new BuldConfigForBuilderSrc(), new BuldConfigForBuilderDest() };

            FrozenGlobalConfig.Apply(applyBuilders);

            FrozenGlobalConfig.Snapshot.ShouldSatisfyAllConditions(() =>
            {
                var snap = FrozenGlobalConfig.GetFrozenSnapshot;

                snap.RuleMap.Count.ShouldBe(2);

                snap.RuleMap.ContainsKey(TypeTuple.Create<ForBuilderSrc, ForBuilderDest>()).ShouldBeTrue();
                snap.RuleMap.ContainsKey(TypeTuple.Create<ForBuilderDest, ForBuilderSrc>()).ShouldBeTrue();

                var src = new ForBuilderSrc() { Name = "Hello", Address = "City 17" };
                var dest = new ForBuilderDest() { NameProxy = "Proxy", AddressProxy = "Proxy" };

                var result = src.Adapt<ForBuilderDest>(snap); //FrozenTypeAdapter<ForBuilderSrc, ForBuilderDest>.Map(src);
                var resultMapToTarget = src.Adapt(dest, snap);//FrozenTypeAdapter<ForBuilderSrc, ForBuilderDest>.MapToTarget(src,dest);

                result.NameProxy.ShouldBe(src.Name);
                result.AddressProxy.ShouldBe(src.Address);
                result.NameProxy.ShouldBe(resultMapToTarget.NameProxy);
                result.AddressProxy.ShouldBe(resultMapToTarget.AddressProxy);

            });
        }

        [TestMethod]
        public void GlobalFrozenConfigInvokerMapToTargetUsingGlobalCache()
        {
            FrozenGlobalConfig.Init(out var snap, init => {

                init.NewConfig<FrozenFoo, FrozenBar>(cfg => { });
            });

            var src = new FrozenFoo { A = 1, List = new List<int> { 1, 2, 3 } };
            var dest = new FrozenBar { A = 2, List = new() };

            //FrozenTypeAdapter<FrozenFoo, FrozenBar>.MapToTarget(src, dest);
            src.Adapt(dest, snap);

            dest.A.ShouldBe(1);
            dest.List.ShouldBe(new List<int> { 1, 2, 3 });
        }

        [TestMethod]
        public void CheckFrozenInvoke()
        {
            FrozenGlobalConfig.Init(out var snap, init => {

                init.NewConfig<Dictionary<string, object>, FrozenSimplePoco>(cfg => { });
            });


            var dictionaryData = new Dictionary<string, object>
                {
                    { "Int32", 32 },
                    { "Int64", 64 }
                };

            var poco = FrozenTypeAdapter<Dictionary<string, object>, FrozenSimplePoco>.Map(dictionaryData);

            var poco2 = FrozenTypeAdapter<Dictionary<string, object>, FrozenSimplePoco>.Map(dictionaryData);


            //  dictionaryData.Adapt<FrozenSimplePoco>();
            poco.Int32.ShouldBe(32);
            poco.Int64.ShouldBe(64L);
        }

        [TestMethod]
        public void TestBenchType()
        {
            FrozenGlobalConfig.Init(out var snap, init => {

                init.NewConfig<FrozenBenchFoo,FrozenBenchFooDTO>(cfg => { });
                init.NewConfig<FrozenCustomer, FrozenCustomerDTO>(cfg => { });
            });

            var resultAdaptFoo = GetFrozenBenchInstance.Adapt<FrozenBenchFooDTO>();
            var resultAdaptCustomer = GetFrozenCustomerInstance.Adapt<FrozenCustomerDTO>();

            var resultFrozenFoo = FrozenTypeAdapter<FrozenBenchFoo, FrozenBenchFooDTO>.Map(GetFrozenBenchInstance);
            var resultFrozenCustomer = FrozenTypeAdapter<FrozenCustomer, FrozenCustomerDTO>.Map(GetFrozenCustomerInstance);

            new object().ShouldSatisfyAllConditions(() => 
            {
                resultFrozenFoo.Foos.ShouldNotBeNull();
                resultFrozenFoo.FooArr.ShouldNotBeNull();
                resultFrozenFoo.IntArr.ShouldNotBeNull();
                resultFrozenFoo.Ints.ShouldNotBeNull();
                resultFrozenCustomer.Addresses.ShouldNotBeNull();
                resultFrozenCustomer.WorkAddresses.ShouldNotBeNull();

                resultAdaptFoo.NullInt.ShouldBe(resultFrozenFoo.NullInt);
            });
        }

        [TestMethod]
        public void FrozenConfigProjectionTest()
        {
            FrozenGlobalConfig.Init(out var snap, init => {

                init.NewConfig<FrozenBenchFoo, FrozenBenchFooDTO>(cfg => { });
            });

            var list = new List<FrozenBenchFoo>() { GetFrozenBenchInstance };

            new object().ShouldSatisfyAllConditions(() =>
            {
                var projectionResult = list.AsQueryable().ProjectToType<FrozenBenchFoo>(snap).First();

                projectionResult.Foos.ShouldNotBeNull();
                projectionResult.FooArr.ShouldNotBeNull();
                projectionResult.IntArr.ShouldNotBeNull();
                projectionResult.Ints.ShouldNotBeNull();
                projectionResult.NullInt.ShouldBe(GetFrozenBenchInstance.NullInt);
            });
        }


        public static FrozenBenchFoo GetFrozenBenchInstance => new FrozenBenchFoo
        {
            Name = "foo",
            Int32 = 12,
            Int64 = 123123,
            NullInt = 16,
            DateTime = DateTime.Now,
            Doublen = 2312112,
            Foo1 = new FrozenBenchFoo { Name = "foo one" },
            Foos = new List<FrozenBenchFoo>
            {
                new FrozenBenchFoo { Name = "j1", Int64 = 123, NullInt = 321 },
                new FrozenBenchFoo { Name = "j2", Int32 = 12345, NullInt = 54321 },
                new FrozenBenchFoo { Name = "j3", Int32 = 12345, NullInt = 54321 },
            },
            FooArr = new[]
            {
                new FrozenBenchFoo { Name = "a1" },
                new FrozenBenchFoo { Name = "a2" },
                new FrozenBenchFoo { Name = "a3" },
            },
            IntArr = new[] { 1, 2, 3, 4, 5 },
            Ints = new[] { 7, 8, 9 },
        };

        public static FrozenCustomer GetFrozenCustomerInstance => new FrozenCustomer
        {
            Id = 1,
            Name = "Eduardo Najera",
            Credit = 234.7m,
            Address = new FrozenAddress { Id = 1, City = "istanbul", Country = "turkey", Street = "istiklal cad." },
            HomeAddress = new FrozenAddress { Id = 2, City = "istanbul", Country = "turkey", Street = "istiklal cad." },
            Addresses = new[]
            {
                new FrozenAddress { Id = 3, City = "istanbul", Country = "turkey", Street = "istiklal cad." },
                new FrozenAddress { Id = 4, City = "izmir",    Country = "turkey", Street = "konak" },
            },
            WorkAddresses = new List<FrozenAddress>
            {
                new FrozenAddress { Id = 5, City = "istanbul", Country = "turkey", Street = "istiklal cad." },
                new FrozenAddress { Id = 6, City = "izmir",    Country = "turkey", Street = "konak" },
            },
        };












    }


    public class FrozenSimplePoco
    {
        public int Int32 { get; set; }
        public long Int64 { get; set; }
    }

    public class FrozenFoo
    {
        public double A { get; set; }
        public List<int> List { get; set; }
    }

    public class FrozenBar
    {
        public double A { get; set; }
        public List<int> List { get; set; }
    }

    public class FrozenBenchFoo
    {
        public string Name { get; set; }

        public int Int32 { get; set; }

        public long Int64 { set; get; }

        public int? NullInt { get; set; }

        public float Floatn { get; set; }

        public double Doublen { get; set; }

        public DateTime DateTime { get; set; }

        public FrozenBenchFoo Foo1 { get; set; }

        public IEnumerable<FrozenBenchFoo> Foos { get; set; }

        public FrozenBenchFoo[] FooArr { get; set; }

        public int[] IntArr { get; set; }

        public IEnumerable<int> Ints { get; set; }
    }

    // DTO copy of Foo.
    public class FrozenBenchFooDTO
    {
        public string Name { get; set; }

        public int Int32 { get; set; }

        public long Int64 { get; set; }

        public int? NullInt { get; set; }

        public float Floatn { get; set; }

        public double Doublen { get; set; }

        public DateTime DateTime { get; set; }

        public FrozenBenchFooDTO Foo1 { get; set; }

        public IEnumerable<FrozenBenchFoo> Foos { get; set; }

        public FrozenBenchFooDTO[] FooArr { get; set; }

        public int[] IntArr { get; set; }

        public IEnumerable<int> Ints { get; set; }
    }


    // Nested object and collection mapping source.
    public class FrozenCustomer
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal? Credit { get; set; }
        public FrozenAddress Address { get; set; }
        public FrozenAddress HomeAddress { get; set; }
        public FrozenAddress[] Addresses { get; set; }
        public ICollection<FrozenAddress> WorkAddresses { get; set; }
    }

    // DTO with flattening and collection shape changes.
    public class FrozenCustomerDTO
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public FrozenAddress Address { get; set; }
        public FrozenAddressDTO HomeAddress { get; set; }
        public FrozenAddressDTO[] Addresses { get; set; }
        public List<FrozenAddressDTO> WorkAddresses { get; set; }
        public string AddressCity { get; set; }
    }

    public class FrozenAddress
    {
        public int Id { get; set; }
        public string Street { get; set; }
        public string City { get; set; }
        public string Country { get; set; }
    }

    public class FrozenAddressDTO
    {
        public int Id { get; set; }
        public string City { get; set; }
        public string Country { get; set; }
    }



}
