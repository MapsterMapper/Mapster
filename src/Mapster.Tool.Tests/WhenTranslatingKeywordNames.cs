using ExpressionDebugger;
using FluentAssertions;
using System.Linq.Expressions;

namespace Mapster.Tool.Tests
{
    public class WhenTranslatingKeywordNames
    {
        public enum KeywordKind
        {
            @default
        }

        public class KeywordSource
        {
            public string? @event { get; set; }
            public KeywordChild? @object { get; set; }
            public string? @params { get; set; }
            public int @uint { get; set; }
        }

        public class KeywordChild
        {
            public int @base { get; set; }
        }

        public class KeywordDest
        {
            public string? @event { get; set; }
            public KeywordChild? @object { get; set; }
            public string? @params { get; set; }
            public int @uint { get; set; }
        }

        [Fact]
        public void Keyword_member_names_are_escaped_in_mapper_code()
        {
            var code = new KeywordSource().BuildAdapter()
                .CreateMapExpression<KeywordDest>()
                .ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "KeywordMapper" });

            code.Should().Contain("@event = p1.@event");
            code.Should().Contain("@base = p1.@object.@base");
            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }

        [Fact]
        public void Keyword_parameter_and_enum_names_are_escaped()
        {
            var parameter = Expression.Parameter(typeof(uint), "uint");
            var lambda = Expression.Lambda(
                Expression.Condition(
                    Expression.Equal(parameter, Expression.Constant(0u)),
                    Expression.Constant(KeywordKind.@default),
                    Expression.Constant(KeywordKind.@default)),
                parameter);

            var code = lambda.ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "KeywordEnumMapper" });

            code.Should().Contain("Map(uint @uint)");
            code.Should().Contain("KeywordKind.@default");
            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void Keyword_names_are_escaped_in_model_code(bool isRecordType, bool isReadOnly)
        {
            var translator = new ExpressionTranslator(new TypeDefinitions
            {
                Namespace = "Generated",
                TypeName = "KeywordModel",
                IsRecordType = isRecordType,
            });
            translator.Properties.Add(new PropertyDefinitions { Name = "event", Type = typeof(string), IsReadOnly = isReadOnly });
            translator.Properties.Add(new PropertyDefinitions { Name = "Default", Type = typeof(int), IsReadOnly = isReadOnly });

            var code = translator.ToString();

            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }
    }
}
