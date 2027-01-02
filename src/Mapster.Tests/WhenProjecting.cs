using System;
using System.Collections.Generic;
using System.Linq;
using Mapster.Tests.Classes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Mapster.Tests
{
    [TestClass]
    public class WhenProjecting
    {
        [TestMethod]
        public void TestTypeConversion()
        {
            TypeTestClassA testA = new TypeTestClassA();
            testA.A = 5;
            testA.B = 2;
            testA.C = 4.5;

            var list = new List<TypeTestClassA>() { testA };

            var bList = list.AsQueryable().ProjectToType<TypeTestClassB>().ToList();

            Assert.IsNotNull(bList);

            Assert.IsTrue(bList.Count == 1);
            Assert.IsTrue(bList[0].A == 5);
            Assert.IsTrue(bList[0].B == 2);
            Assert.IsTrue(bList[0].C == 4.5m);
        }

        [TestMethod]
        public void TestProjectionConfiguration()
        {
            ConfigTestClassA testA = new ConfigTestClassA();
            testA.A = 5;
            testA.B = "2";
            testA.C = 4.5;

            var list = new List<ConfigTestClassA>() { testA };
            
            TypeAdapterConfig<ConfigTestClassA, ConfigTestClassB>
                .NewConfig()
                .Ignore(dest => dest.A)
                .Map(dest => dest.B, src => Convert.ToInt32(src.B))
                .Map(dest => dest.C, src => src.C.ToString());

            var bList = list.AsQueryable().ProjectToType<ConfigTestClassB>().ToList();

            Assert.IsNotNull(bList);

            Assert.IsTrue(bList.Count == 1);
            Assert.IsTrue(bList[0].A == null);
            Assert.IsTrue(bList[0].B == int.Parse(testA.B));
            Assert.IsTrue(bList[0].C == testA.C.ToString());
        }

        [TestMethod]
        public void TestPocoTypeMapping()
        {
            var products = new[]
            {
                new Product {Id = Guid.NewGuid(), Title = "ProductA", CreatedUser = new User {Name = "UserA"}, OrderLines = new List<OrderLine>()},
                new Product {Id = Guid.NewGuid(), Title = "ProductB", CreatedUser = null, OrderLines = new List<OrderLine>()},
            };

            var resultQuery = products.AsQueryable().ProjectToType<ProductDTO>();
            var expectedQuery = from Param_0 in products.AsQueryable()
                                select new ProductDTO
                                {
                                    Id = Param_0.Id,
                                    Title = Param_0.Title,
                                    CreatedUserName = Param_0.CreatedUser.Name,
                                    ModifiedUser = Param_0.ModifiedUser == null ? null : new UserDTO { Id = Param_0.ModifiedUser.Id, Email = Param_0.ModifiedUser.Email },
                                    OrderLines = (from Param_1 in Param_0.OrderLines
                                                  select new OrderLineListDTO
                                                  {
                                                      Id = Param_1.Id,
                                                      UnitPrice = Param_1.UnitPrice,
                                                      Amount = Param_1.Amount,
                                                      Discount = Param_1.Discount,
                                                  }).ToList()
                                };
            resultQuery.ToString().ShouldBe(expectedQuery.ToString());
        }

        [TestMethod]
        public void TestCollectionConversionWithSameElementType()
        {
            var sources = new[]
            {
                new CollectionClassA
                {
                    Names = new[] { "a", "b" },
                    Ids = new HashSet<Guid> { Guid.NewGuid(), Guid.NewGuid() },
                    Numbers = new int?[] { 1, null },
                    Tags = new List<string> { "c", "d" },
                    Users = new HashSet<User> { new User { Name = "UserA" } },
                    Nested = new NestedCollectionClassA { Days = new[] { DayOfWeek.Monday, DayOfWeek.Friday } },
                },
            };

            var resultQuery = sources.AsQueryable().ProjectToType<CollectionClassB>();
            var expectedQuery = from Param_0 in sources.AsQueryable()
                                select new CollectionClassB
                                {
                                    Names = new List<string>(Param_0.Names),
                                    Ids = new List<Guid>(Param_0.Ids),
                                    Numbers = new List<int?>(Param_0.Numbers),
                                    Tags = new HashSet<string>(Param_0.Tags),
                                    Users = Param_0.Users.ToList(),
                                    Nested = Param_0.Nested == null ? null : new NestedCollectionClassB { Days = new List<DayOfWeek>(Param_0.Nested.Days) },
                                };
            resultQuery.ToString().ShouldBe(expectedQuery.ToString());

            var source = sources.Single();
            var result = resultQuery.Single();
            result.Names.ShouldBe(source.Names);
            result.Ids.ShouldBe(source.Ids);
            result.Numbers.ShouldBe(source.Numbers);
            result.Tags.ShouldBe(source.Tags);
            result.Users.ShouldBe(source.Users);
            result.Nested.Days.ShouldBe(source.Nested.Days);
        }

        [TestMethod]
        public void TestCollectionInterfacesAreOnlyCast()
        {
            var sources = new[] { new InterfaceClassA { Same = new List<string> { "a" }, Assignable = new[] { 1 }, Cast = new List<string> { "b" } } };

            // EF Core can read a column of strings as another list type, but SQLite and SQL Server can't run "Param_0.Cast.ToList()"
            var resultQuery = sources.AsQueryable().ProjectToType<InterfaceClassB>();
            var expectedQuery = from Param_0 in sources.AsQueryable()
                                select new InterfaceClassB
                                {
                                    Same = Param_0.Same,
                                    Assignable = Param_0.Assignable,
                                    Cast = (List<string>)Param_0.Cast,
                                };
            resultQuery.ToString().ShouldBe(expectedQuery.ToString());
            resultQuery.Single().Cast.ShouldBe(new[] { "b" });
        }

        #region TestClasses

        public class CollectionClassA
        {
            public string[] Names { get; set; }
            public HashSet<Guid> Ids { get; set; }
            public int?[] Numbers { get; set; }
            public List<string> Tags { get; set; }
            public HashSet<User> Users { get; set; }
            public NestedCollectionClassA Nested { get; set; }
        }

        public class CollectionClassB
        {
            public List<string> Names { get; set; }
            public List<Guid> Ids { get; set; }
            public List<int?> Numbers { get; set; }
            public HashSet<string> Tags { get; set; }
            public List<User> Users { get; set; }
            public NestedCollectionClassB Nested { get; set; }
        }

        public class NestedCollectionClassA
        {
            public DayOfWeek[] Days { get; set; }
        }

        public class NestedCollectionClassB
        {
            public List<DayOfWeek> Days { get; set; }
        }

        public class InterfaceClassA
        {
            public List<string> Same { get; set; }
            public int[] Assignable { get; set; }
            public ICollection<string> Cast { get; set; }
        }

        public class InterfaceClassB
        {
            public List<string> Same { get; set; }
            public IReadOnlyList<int> Assignable { get; set; }
            public List<string> Cast { get; set; }
        }

        #endregion
    }
}
