using ExpressionDebugger;
using FluentAssertions;
using System.Linq.Expressions;

namespace Mapster.Tool.Tests
{
    public class WhenTranslatingNestedLambda
    {
        public class LambdaItem
        {
            public int OwnerId { get; set; }
            public int Price { get; set; }
        }

        public class LambdaSource
        {
            public int Id { get; set; }
            public LambdaItem[] Items { get; set; } = Array.Empty<LambdaItem>();
        }

        public class LambdaDest
        {
            public int Id { get; set; }
            public int Total { get; set; }
            public string? TotalString { get; set; }
            public LambdaDest? Dest { get; set; }
        }

        [Fact]
        public void Lambda_using_the_source_is_written_inline()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<LambdaSource, LambdaDest>()
                .Map(d => d.Total, s => s.Items.Where(i => i.OwnerId == s.Id).Sum(i => i.Price));

            var code = new LambdaSource().BuildAdapter(config)
                .CreateMapExpression<LambdaDest>()
                .ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "LambdaMapper" });

            code.Should().Contain("(i => i.OwnerId == p1.Id)");
            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }

        [Fact]
        public void Lambda_using_the_source_works_for_a_number_a_string_and_an_object()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<LambdaItem, LambdaDest>()
                .Map(d => d.Id, s => s.OwnerId);
            config.NewConfig<LambdaSource, LambdaDest>()
                .Map(d => d.Total, s => s.Items.Where(i => i.OwnerId == s.Id).Sum(i => i.Price))
                .Map(d => d.TotalString, s => s.Items.Where(i => i.OwnerId == s.Id).Sum(i => i.Price))
                .Map(d => d.Dest, s => s.Items.Where(i => i.OwnerId == s.Id).FirstOrDefault());

            var code = new LambdaSource().BuildAdapter(config)
                .CreateMapExpression<LambdaDest>()
                .ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "LambdaMapper" });

            code.Should().Contain("(i => i.OwnerId == p1.Id)", Exactly.Times(3));
            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }

        [Fact]
        public void Lambda_using_the_parameter_of_another_lambda_is_written_inline()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<LambdaItem[], LambdaDest>()
                .Map(d => d.Total, s => s.Sum(i => new[] { 1, 2 }.Count(n => n == i.OwnerId)));

            var code = Array.Empty<LambdaItem>().BuildAdapter(config)
                .CreateMapExpression<LambdaDest>()
                .ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "LambdaMapper" });

            code.Should().Contain("(n => n == i.OwnerId)");
            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }

        public static int Apply(Func<int, int> func, int value) => func(value);

        [Fact]
        public void Lambda_using_a_parameter_that_is_declared_again_inside_is_written_inline()
        {
            // x => Apply(y => Apply(x => x * 2, y) + x, x), both x are the same object
            var x = Expression.Parameter(typeof(int), "x");
            var y = Expression.Parameter(typeof(int), "y");
            var apply = typeof(WhenTranslatingNestedLambda).GetMethod(nameof(Apply))!;
            var inner = Expression.Lambda<Func<int, int>>(Expression.Multiply(x, Expression.Constant(2)), x);
            var middle = Expression.Lambda<Func<int, int>>(Expression.Add(Expression.Call(apply, inner, y), x), y);
            var outer = Expression.Lambda<Func<int, int>>(Expression.Call(apply, middle, x), x);

            var code = outer.ToScript(new ExpressionDefinitions { IsStatic = true, MethodName = "Map", Namespace = "Generated", TypeName = "LambdaMapper" });

            CompileValidator.TryCompile(code, out var errors).Should().BeTrue(errors);
        }
    }
}
