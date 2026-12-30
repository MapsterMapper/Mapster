using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using Shouldly;

namespace Mapster.JsonNet.Tests
{
    [TestClass]
    public class JsonMappingTest
    {
        private static TypeAdapterConfig _config;

        [ClassInitialize]
        public static void Setup(TestContext context)
        {
            _config = new TypeAdapterConfig();
            _config.EnableJsonMapping();
        }

        [TestMethod]
        public void JsonToJson()
        {
            var json = new JObject();
            var result = json.Adapt<JObject>(_config);
            result.ShouldBe(json);
        }

        [TestMethod]
        public void FromString()
        {
            var str = @"{ ""foo"": ""bar"" }";
            var result = str.Adapt<JObject>(_config);
            result["foo"].ShouldBe("bar");
        }

        [TestMethod]
        public void ToStringTest()
        {
            var json = new JObject {["foo"] = "bar"};
            var result = json.Adapt<string>(_config);
            result.ShouldContainWithoutWhitespace(@"{""foo"":""bar""}");
        }

        [TestMethod]
        public void FromObject()
        {
            var obj = new Mock {foo = "bar"};
            var result = obj.Adapt<JObject>(_config);
            result["foo"].ShouldBe("bar");
        }

        [TestMethod]
        public void ToObject()
        {
            var json = new JObject { ["foo"] = "bar" };
            var result = json.Adapt<Mock>(_config);
            result.foo.ShouldBe("bar");
        }

        /// <summary>
        /// Not working yet: see #1069.
        /// </summary>
        [Ignore]
        [TestMethod]
        public void NullMemberToJson()
        {
            var result = new ObjectHolder().Adapt<JsonHolder>(_config);
            result.Data.ShouldBeNull();
        }

        /// <summary>
        /// Not working yet: see #1069.
        /// </summary>
        [Ignore]
        [TestMethod]
        public void NullJsonMemberToObject()
        {
            var result = new JsonHolder().Adapt<ObjectHolder>(_config);
            result.Data.ShouldBeNull();
        }

        /// <summary>
        /// Not working yet: see #1069.
        /// </summary>
        [Ignore]
        [TestMethod]
        public void NullJsonMemberToValueType()
        {
            var result = new JTokenHolder().Adapt<ValueHolder>(_config);
            result.Data.ShouldBe(0);
        }

        /// <summary>
        /// Not working yet: see #1069.
        /// </summary>
        [Ignore]
        [TestMethod]
        public void ValueTypeMemberToJson()
        {
            var result = new ValueHolder { Data = 5 }.Adapt<JTokenHolder>(_config);
            result.Data.Value<int>().ShouldBe(5);
        }
    }

    public class ObjectHolder
    {
        public Mock Data { get; set; }
    }

    public class JsonHolder
    {
        public JObject Data { get; set; }
    }

    public class JTokenHolder
    {
        public JToken Data { get; set; }
    }

    public class ValueHolder
    {
        public int Data { get; set; }
    }

    public class Mock
    {
        public string foo { get; set; }
    }
}
