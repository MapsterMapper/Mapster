using ExpressionDebugger;
using FluentAssertions;

namespace Mapster.Tool.Tests
{
    public class WhenTranslatingCoalesce
    {
        public class CoalesceSource
        {
            public bool UseNick { get; set; }
            public string? Nick { get; set; }
            public string? First { get; set; }
        }

        public class CoalesceDest
        {
            public string? Left { get; set; }
            public string? Right { get; set; }
        }

        [Fact]
        public void Conditional_inside_coalesce_keeps_brackets()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<CoalesceSource, CoalesceDest>()
                .Map(d => d.Left, s => (s.UseNick ? s.Nick : s.First) ?? "none")
                .Map(d => d.Right, s => s.Nick ?? (s.UseNick ? "a" : "b"));

            var code = new CoalesceSource().BuildAdapter(config)
                .CreateMapExpression<CoalesceDest>()
                .ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "CoalesceMapper" });

            code.Should().Contain("(p1.UseNick ? p1.Nick : p1.First) ?? \"none\"");
            code.Should().Contain("p1.Nick ?? (p1.UseNick ? \"a\" : \"b\")");
            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }
    }
}
