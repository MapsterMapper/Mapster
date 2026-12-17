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
        public void NullSrcActiveCollectionType()
        {
            var config = new TypeAdapterConfig();
            config.Default.TransformNullToEmptyCollection(true);
            config.Default.IgnoredNullSourceWhenMapToTarget(true);
            
            var mapper = new Mapper(config);

            NullSource src = null;
            List<string>? srcList = null;
            NullSourceInsaider sourceInsaider = new();
            List<string> destList = new() { "Hello", "World" };
            DestNotNullSourceInsaider destInsaider = new() { Strings = destList };

            var result = src.Adapt<List<string>>(config);
            var resultToICollection = srcList.Adapt<List<string>, ICollection<string>>(config);
            var resultInsaider = sourceInsaider.Adapt<DestNotNullSourceInsaider>(config);

            var resultMapper = mapper.Map<List<string>>(srcList);
            var resultIsArray = mapper.Map<string[]>(srcList);
            var resultMapNonGeneric = mapper.Map(srcList, typeof(List<string>), typeof(List<string>));

            var resultMapToTarget = mapper.Map(srcList, destList);
            var resultMapToTargetInsaider = sourceInsaider.Adapt(destInsaider,config);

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
                    resultMapNonGeneric.ShouldNotBeNull();

                    resultMapToTarget.ShouldNotBeNull();
                    object.ReferenceEquals(resultMapToTarget, destList).ShouldBeTrue();
                    resultMapToTargetInsaider.Strings.ShouldNotBeNull();
                    object.ReferenceEquals(resultMapToTargetInsaider.Strings, destList).ShouldBeTrue();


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
        public void NullSrcActiveMemberOfCollectionTypeInRecordType()
        {
            var config = new TypeAdapterConfig();
            config.Default.TransformNullToEmptyCollection(true);
            config.Default.IgnoredNullSourceWhenMapToTarget(true);

            List<string> destList = new() { "Hello", "World" };

            NullSourceInsaider nullSrc = null;
            NullSourceInsaider sourceInsaider = new();
            RecordDestNotNullSourceInsaider dest = new() { Strings = destList };

            var resultMap = sourceInsaider.Adapt<RecordDestNotNullSourceInsaider>(config);
            var resultMapToTarget = sourceInsaider.Adapt(dest, config);

            var resultMapToTargetWhenSrcNull = nullSrc.Adapt(dest, config);

            new object().ShouldSatisfyAllConditions(() =>
            {
                resultMap.Strings.ShouldNotBeNull();
                resultMapToTarget.Strings.ShouldNotBeNull();

                object.ReferenceEquals(resultMapToTarget.Strings, destList).ShouldBeTrue();

                //for records or immutable type behavior for
                //IgnoredNullSourceWhenMapToTarget(true);
                //has been equal result = dest with { }
                object.ReferenceEquals(resultMapToTargetWhenSrcNull,dest).ShouldBeFalse();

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

        public record RecordDestNotNullSourceInsaider
        {
            public List<string> Strings { get; set; }
        }
    }
}
