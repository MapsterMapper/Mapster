using ExpressionDebugger;
using FluentAssertions;

namespace Mapster.Tool.Tests
{
    public class WhenTranslatingRightOperand
    {
        public class OperandSource
        {
            public int Price { get; set; }
            public int Quantity { get; set; }
            public string? Name { get; set; }
        }

        public class OperandDest
        {
            public int Divide { get; set; }
            public int Modulo { get; set; }
            public int Left { get; set; }
            public int Checked { get; set; }
            public string? Concat { get; set; }
        }

        [Fact]
        public void Right_operand_with_same_precedence_keeps_brackets()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<OperandSource, OperandDest>()
                .Map(d => d.Divide, s => s.Price * (s.Quantity / 12))
                .Map(d => d.Modulo, s => s.Price * (s.Quantity % 12))
                .Map(d => d.Left, s => s.Quantity / 12 * s.Price)
                .Map(d => d.Checked, s => checked(s.Price * (s.Quantity / 12)))
                .Map(d => d.Concat, s => s.Price + (s.Quantity + s.Name));

            var code = new OperandSource().BuildAdapter(config)
                .CreateMapExpression<OperandDest>()
                .ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "OperandMapper" });

            code.Should().Contain("Divide = p1.Price * (p1.Quantity / 12)");
            code.Should().Contain("Modulo = p1.Price * (p1.Quantity % 12)");
            code.Should().Contain("Left = p1.Quantity / 12 * p1.Price");
            code.Should().Contain("Checked = p1.Price * (p1.Quantity / 12)");
            code.Should().Contain("Concat = (object)p1.Price + ((object)p1.Quantity + p1.Name)");
            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }
    }
}
