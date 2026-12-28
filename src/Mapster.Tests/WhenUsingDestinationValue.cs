using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Mapster.Tests
{
    [TestClass]
    public class WhenUsingDestinationValue
    {
        [TestMethod]
        public void MapUsingDestinationValue()
        {
            TypeAdapterConfig.GlobalSettings.Compiler = exp => exp.CompileWithDebugInfo();
            TypeAdapterConfig.GlobalSettings.Default.ShallowCopyForSameType(true);
            TypeAdapterConfig<Invoice, InvoiceDto>.NewConfig().TwoWays();

            var strings = new[] { "One, Two, Three" };
            var dto = new InvoiceDto
            {
                Id = 1,
                DocumentNumber = "AA001",
                SupplierCompany = "COM01",
                SupplierName = "Apple",
                Numbers = Enumerable.Range(1, 5).ToList(),
                Strings = strings,
            };
            var poco = dto.Adapt<Invoice>();
            poco.Id.ShouldBe(dto.Id);
            poco.DocumentNumber.ShouldBe("FOO");
            poco.Supplier.Name.ShouldBe(dto.SupplierName);
            poco.Supplier.Company.ShouldBe(dto.SupplierCompany);
            poco.Numbers.ShouldBe(Enumerable.Range(1, 5));
            poco.Strings.ShouldBe(strings);
        }

        [TestMethod]
        public void MapToTargetUsingDestinationCollection()
        {
            MapToDestinationCollection(new List<int> { 2, 3, 5 }, new List<int> { 11 });
        }

        /// <summary>
        /// https://github.com/MapsterMapper/Mapster/pull/1062
        /// Not working yet: the shared list is cleared before its items are read.
        /// </summary>
        [Ignore]
        [TestMethod]
        public void MapToTargetUsingDestinationCollectionSharedWithSource()
        {
            var items = new List<int> { 2, 3, 5 };

            MapToDestinationCollection(items, items);
        }

        /// <summary>
        /// https://github.com/MapsterMapper/Mapster/issues/410
        /// </summary>
        [TestMethod]
        public void MappingToReadonlyPropertyWhenPocoDetectRegression()
        {
            var studentDto = new StudentDtoOrigin { Name = "Marta" };

            Should.NotThrow(() =>
            {
                var student = studentDto.Adapt<StudentOrigin>();  // No exception.
            });
        }

        [TestMethod]
        public void MappingToReadonlyAutoPropertyPrimitiveOrImmutableType()
        {
            var studentDto = new StudentDtoOrigin { Name = "Marta" };
            var UseDestinationValue = studentDto.Adapt<StudentOrigin>();
            var NotUseDestinationValue = studentDto.Adapt<StudentOriginNoUseDestinationValue>();

            UseDestinationValue.Name.ShouldBe(studentDto.Name);
            NotUseDestinationValue.Name.ShouldBe("John"); // not modified Name == "John" - origin value
        }

        private static void MapToDestinationCollection(List<int> sourceItems, List<int> destinationItems)
        {
            var source = new CollectionSource { Items = sourceItems };
            var destination = new CollectionDestination(destinationItems);

            var result = source.Adapt(destination, new TypeAdapterConfig());

            result.ShouldBeSameAs(destination);
            result.Items.ShouldBeSameAs(destinationItems);
            result.Items.ShouldBe(new[] { 2, 3, 5 });
            sourceItems.ShouldBe(new[] { 2, 3, 5 });
        }

        #region TestClasses

        public class CollectionSource
        {
            public IEnumerable<int> Items { get; set; }
        }

        public class CollectionDestination
        {
            public CollectionDestination(ICollection<int> items) => Items = items;

            [UseDestinationValue]
            public ICollection<int> Items { get; }
        }

        public class StudentOriginNoUseDestinationValue
        {
            public string Name { get; } = "John"; // readonly primitive type autoproperty
        }

        public class StudentOrigin
        {
            [UseDestinationValue]
            public string Name { get; } = "John"; // readonly primitive type autoproperty
        }

        public class StudentDtoOrigin
        {

            public string Name { get; set; }
        }


        public class ContractingParty
        {
            public string Name { get; set; }
            public string Company { get; set; }
        }

        public class Invoice
        {
            public long Id { get; set; }

            [UseDestinationValue] 
            public string DocumentNumber { get; set; } = "FOO";

            [UseDestinationValue]
            public ContractingParty Supplier { get; } = new ContractingParty();

            [UseDestinationValue]
            public ICollection<int> Numbers { get; } = new List<int>();

            [UseDestinationValue]
            public ICollection<string> Strings { get; } = new List<string>();
        }

        public class InvoiceDto
        {
            public long Id { get; set; }
            public string DocumentNumber { get; set; }
            public string SupplierName { get; set; }
            public string SupplierCompany { get; set; }
            public IEnumerable<int> Numbers { get; set; }
            public ICollection<string> Strings { get; set; }
        }

        #endregion TestClasses
    }
}
