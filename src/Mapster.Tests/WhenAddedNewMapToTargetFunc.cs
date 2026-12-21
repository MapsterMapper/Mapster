using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using System.Collections.Generic;

namespace Mapster.Tests
{
    [TestClass]
    public class WhenAddedNewMapToTargetFunc
    {
        [TestMethod]
        public void NewGenericMapToTarget()
        {
            var config = new TypeAdapterConfig();
            config.Default.TransformNullToEmptyCollection(true);

            List<string> source = null;
            var result = new List<string> { "Hello", "World" };
            var resultNull = new List<string> { "Hello", "World" };

            source.Adapt(ref result, config);
            source.Adapt(ref resultNull);

            result.ShouldBeEmpty();
            resultNull.ShouldBeNull();
        }

        [TestMethod]
        public void NewNonGenericMapToTarget()
        {
            var config = new TypeAdapterConfig();
            config.Default.TransformNullToEmptyCollection(true);

            List<string> source = null;
            object result = new List<string> { "Hello", "World" };
            object resultNull = new List<string> { "Hello", "World" };

            source.Adapt(ref result, typeof(List<string>), typeof(List<string>),  config);
            source.Adapt(ref resultNull, typeof(List<string>), typeof(List<string>));

            result.ShouldNotBeNull();
            resultNull.ShouldBeNull();
        }

    }
}
