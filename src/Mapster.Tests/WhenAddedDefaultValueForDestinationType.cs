using MapsterMapper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using System.Collections.Generic;

namespace Mapster.Tests
{
    [TestClass]
    public class WhenAddedDefaultValueForDestinationType
    {
        [TestMethod]
        public void NullSrcActiveCollcetionType()
        {
            var config = new TypeAdapterConfig();
            config.Default.TransformNullToEmptyCollection(true);

            var mapper = new Mapper(config);

            NullSource src = null;
            List<string>? srcList = null;
            NullSourceInsaider sourceInsaider = new();

            var result = src.Adapt<List<string>>(config);
            var resultToICollection = srcList.Adapt<List<string>, ICollection<string>>(config);
            var resultInsaider = sourceInsaider.Adapt<DestNotNullSourceInsaider>(config);

            var resultMapper = mapper.Map<List<string>>(srcList);
            var resultIsArray = mapper.Map<string[]>(srcList);



            new object()
                .ShouldSatisfyAllConditions(() =>
                {
                    ICollection<string> notError = null;

                    Should.NotThrow(() =>
                    {
                       notError = src.Adapt<ICollection<string>>(config);
                    });

                    notError.ShouldNotBeNull();
                    result.ShouldNotBeNull();
                    resultMapper.ShouldNotBeNull();
                    resultIsArray.ShouldNotBeNull();
                    resultToICollection.ShouldNotBeNull();
                    resultInsaider.Strings.ShouldNotBeNull();
                    
                });
        }

        [TestMethod]
        public void NullSrcActiveCollcetionType_CorrectWork_WithIgnoreNullValues()
        {
            var config = new TypeAdapterConfig();
            config.Default.TransformNullToEmptyCollection(true);

            config.NewConfig<NullSourceInsaider, DestNotNullSourceInsaider>()
                 .IgnoreNullValues(true);

            NullSourceInsaider sourceInsaider = new();
            DestNotNullSourceInsaider dest = new() { Strings = new() { "Hello", "World" } };

            var resultInsaider = sourceInsaider.Adapt(dest,config);

            new object()
                .ShouldSatisfyAllConditions(() =>
                {
                    resultInsaider.Strings.ShouldNotBeNull();
                    resultInsaider.Strings.Count.ShouldBe(2);
                });
        }

        [TestMethod]
        public void NullSrcActive_MultiDimensionalArray()
        {
            var config = new TypeAdapterConfig();
            config.Default.TransformNullToEmptyCollection(true);

            var source = new List<int> { 1, 2, 3, 4, 5 };
            List<int> sourceNull = null;

            var result = sourceNull.Adapt<int[,]>(config);
            var resultJaggedArray = sourceNull.Adapt<int[][,]>(config);

            new object()
                .ShouldSatisfyAllConditions(() =>
                {
                    result.ShouldNotBeNull();
                    resultJaggedArray.ShouldNotBeNull();

                    result.Length.ShouldBe(0);
                    resultJaggedArray.Length.ShouldBe(0);
                });
        }

        public class NullSource
        {

        }

        public class NullSourceInsaider
        {
            public List<string> Strings {  get; set; }
        }

        public class DestNotNullSourceInsaider
        {
            public List<string> Strings { get; set; }
        }
    }
}
