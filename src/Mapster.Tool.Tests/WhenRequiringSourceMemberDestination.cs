using FluentAssertions;
using Mapster.Tool.Tests.Helpers;

namespace Mapster.Tool.Tests
{
    [Collection(nameof(Generators.GenerateExtensions))]
    public class WhenRequiringSourceMemberDestination : TestBase
    {
        [Fact]
        public void Ignored_property_of_generated_model_is_not_reported()
        {
            var extensions = new List<string>();

            Generators.GenerateExtensions(ConfigHelpers.optExtentions, extensions);

            var code = extensions.Single(it => it.Contains(nameof(StrictSourceDto)));
            code.Should().Contain("Name = ").And.NotContain("Secret");
        }

        [Fact]
        public void Ignored_property_does_not_hide_another_property_mapped_to_its_name()
        {
            var extensions = new List<string>();

            Generators.GenerateExtensions(ConfigHelpers.optExtentions, extensions);

            var code = extensions.Single(it => it.Contains(nameof(RenamedSourceDto)));
            code.Should().Contain("Name = p1.FullName");
        }
    }

    public class StrictSource
    {
        public string? Name { get; set; }
        public string? Secret { get; set; }
    }

    public class StrictSourceDto
    {
        public string? Name { get; set; }
    }

    public class RenamedSource
    {
        public string? Name { get; set; }
        public string? FullName { get; set; }
    }

    public class RenamedSourceDto
    {
        public string? Name { get; set; }
    }

    public class StrictSourceCodeGeneration : ICodeGenerationRegister
    {
        public void Register(CodeGenerationConfig config)
        {
            config.AdaptTo("[name]Dto")
                .RequireSourceMemberDestination(true)
                .ForType<StrictSource>(it => it.Ignore(source => source.Secret));

            config.AdaptTo("[name]Dto")
                .ForType<RenamedSource>(it =>
                {
                    it.Ignore(source => source.Name);
                    it.Map(source => source.FullName, "Name");
                });

            config.GenerateMapper("[name]Mapper")
                .ForType<StrictSource>()
                .ForType<RenamedSource>();
        }
    }
}
