using Mapster;
using Shouldly;
using Xunit;

namespace Mapster.Tests
{
    /// <summary>
    /// Tests for https://github.com/MapsterMapper/Mapster/issues/1037
    /// Compile fails when DestinationType is an abstract record type.
    /// </summary>
    public class WhenMappingAbstractRecordRegression
    {
        [Fact]
        public void Adapt_Wrapper_With_Abstract_Record_Destination_Does_Not_Throw()
        {
            var config = new TypeAdapterConfig();
            var source = new RecordWrapper(new ConcreteRecord(1));

            var mapped = source.Adapt<RecordWrapper>(config);

            mapped.Base.ShouldBeOfType<ConcreteRecord>();
            ((ConcreteRecord)mapped.Base).Value.ShouldBe(1);
            ReferenceEquals(source.Base, mapped.Base).ShouldBeTrue();
        }

        [Fact]
        public void Adapt_Wrapper_With_Abstract_Class_Destination_Still_Works()
        {
            var config = new TypeAdapterConfig();
            var source = new ClassWrapper(new ConcreteClass(1));

            var mapped = source.Adapt<ClassWrapper>(config);

            mapped.Base.ShouldBeOfType<ConcreteClass>();
            ReferenceEquals(source.Base, mapped.Base).ShouldBeTrue();
        }

        [Fact]
        public void Adapt_Abstract_Record_Same_Type_Preserves_Derived_Instance()
        {
            BaseRecord source = new ConcreteRecord(7);

            var mapped = source.Adapt<BaseRecord>();

            mapped.ShouldBeOfType<ConcreteRecord>();
            ((ConcreteRecord)mapped).Value.ShouldBe(7);
            ReferenceEquals(source, mapped).ShouldBeTrue();
        }

        [Fact]
        public void Adapt_Derived_Concrete_Record_To_Abstract_Record()
        {
            var source = new ConcreteRecord(3);

            var mapped = source.Adapt<BaseRecord>();

            mapped.ShouldBeOfType<ConcreteRecord>();
            ((ConcreteRecord)mapped).Value.ShouldBe(3);
        }

        [Fact]
        public void Adapt_Derived_Concrete_Records_Still_Map_By_Value()
        {
            var source = new ConcreteRecord(11);

            var mapped = source.Adapt<ConcreteRecord>();

            mapped.Value.ShouldBe(11);
            ReferenceEquals(source, mapped).ShouldBeFalse();
        }

        [Fact]
        public void Adapt_Null_Abstract_Record_Member_Maps_To_Null()
        {
            var source = new RecordWrapper(null);

            var mapped = source.Adapt<RecordWrapper>();

            mapped.Base.ShouldBeNull();
        }

        [Fact]
        public void DirectAssignmentForSameType_Still_Assigns_Record_Instance()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<ConcreteRecord, ConcreteRecord>()
                .DirectAssignmentForSameType(true);

            var source = new ConcreteRecord(5);
            var mapped = source.Adapt<ConcreteRecord>(config);

            ReferenceEquals(source, mapped).ShouldBeTrue();
        }

        [Fact]
        public void DirectAssignmentForSameType_Still_Works_For_Abstract_Record()
        {
            var config = new TypeAdapterConfig();
            config.ForDestinationType<BaseRecord>()
                .DirectAssignmentForSameType(true);

            var source = new RecordWrapper(new ConcreteRecord(1));
            var mapped = source.Adapt<RecordWrapper>(config);

            mapped.Base.ShouldBeOfType<ConcreteRecord>();
            ReferenceEquals(source.Base, mapped.Base).ShouldBeTrue();
        }

        [Fact]
        public void Abstract_Record_With_Members_Behaves_Like_Abstract_Class_With_Members()
        {
            var recordSource = new RecordWithPropWrapper(new ConcreteRecordWithProp(4));
            var classSource = new ClassWithPropWrapper(new ConcreteClassWithProp { Value = 4 });

            var recordEx = Should.Throw<CompileException>(() => recordSource.Adapt<RecordWithPropWrapper>());
            var classEx = Should.Throw<CompileException>(() => classSource.Adapt<ClassWithPropWrapper>());

            recordEx.ToString().ShouldContain("BaseRecordWithProp");
            classEx.ToString().ShouldContain("BaseClassWithProp");
        }

        private abstract record BaseRecord;
        private sealed record ConcreteRecord(int Value) : BaseRecord;
        private sealed record RecordWrapper(BaseRecord Base);

        private abstract class BaseClass
        {
        }

        private sealed class ConcreteClass : BaseClass
        {
            public ConcreteClass(int value)
            {
                Value = value;
            }

            public int Value { get; }
        }

        private sealed record ClassWrapper(BaseClass Base);

        private abstract record BaseRecordWithProp
        {
            public int Value { get; init; }
        }

        private sealed record ConcreteRecordWithProp : BaseRecordWithProp
        {
            public ConcreteRecordWithProp(int value)
            {
                Value = value;
            }
        }

        private sealed record RecordWithPropWrapper(BaseRecordWithProp Base);

        private abstract class BaseClassWithProp
        {
            public int Value { get; set; }
        }

        private sealed class ConcreteClassWithProp : BaseClassWithProp
        {
        }

        private sealed record ClassWithPropWrapper(BaseClassWithProp Base);
    }
}
