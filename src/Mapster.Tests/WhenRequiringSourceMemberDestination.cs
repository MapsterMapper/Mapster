using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Mapster.Tests
{
    [TestClass]
    public class WhenRequiringSourceMemberDestination
    {
        private static TypeAdapterConfig StrictConfig() => new TypeAdapterConfig { RequireSourceMemberDestination = true };

        private static void ShouldReport(Action action, Type source, params string[] members)
        {
            var ex = Should.Throw<InvalidOperationException>(action);
            ex.ToString().ShouldContain(
                $"The following members of source class {source} do not have a corresponding destination member mapped or ignored:{string.Join(",", members)}{Environment.NewLine}");
        }

        [TestMethod]
        public void Unmapped_Source_Members_Are_Allowed_By_Default()
        {
            var config = new TypeAdapterConfig();
            config.RequireSourceMemberDestination.ShouldBeFalse();
            config.NewConfig<Dao, Dto>().Compile();

            new Dao { Id = 1, Name = "a", Added = "b" }.Adapt<Dto>(config).Name.ShouldBe("a");
        }

        [TestMethod]
        public void Global_Setting_Names_Every_Unmapped_Source_Member()
        {
            var config = StrictConfig();
            ShouldReport(() => config.NewConfig<Dao, Dto>().Compile(), typeof(Dao), "Added", "AddedField");
            ShouldReport(() => new Dao().Adapt<Dto>(StrictConfig()), typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Type_Pair_Setting_Takes_Precedence()
        {
            ShouldReport(() => new TypeAdapterConfig().NewConfig<Dao, Dto>().RequireSourceMemberDestination(true).Compile(),
                typeof(Dao), "Added", "AddedField");

            StrictConfig().NewConfig<Dao, Dto>().RequireSourceMemberDestination(false).Compile();
        }

        [TestMethod]
        public void Setting_Is_Kept_By_Clone_And_Fork()
        {
            ShouldReport(() => new Dao().Adapt<Dto>(StrictConfig().Clone()), typeof(Dao), "Added", "AddedField");
            ShouldReport(() => new Dao().Adapt<Dto>(new TypeAdapterConfig().Fork(it => it.RequireSourceMemberDestination = true)),
                typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Attribute_Enables_Setting()
        {
            ShouldReport(() => new AttributeDao().Adapt<Dto>(new TypeAdapterConfig()), typeof(AttributeDao), "Added");
        }

        [TestMethod]
        public void Attribute_Builder_Enables_Setting()
        {
            var attribute = new AdaptToAttribute(typeof(Dto));
            new AdaptAttributeBuilder(attribute).RequireSourceMemberDestination(true);

            ShouldReport(() => new TypeAdapterConfig().NewConfig<Dao, Dto>().ApplyAdaptAttribute(attribute).Compile(),
                typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Map_To_Target_Is_Checked()
        {
            ShouldReport(() => new Dao().Adapt(new Dto(), StrictConfig()), typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Projection_Is_Checked()
        {
            ShouldReport(() => new[] { new Dao() }.AsQueryable().ProjectToType<Dto>(StrictConfig()).ToList(),
                typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Nested_Collection_Item_Is_Checked()
        {
            ShouldReport(() => new Parent { Children = new List<Dao> { new Dao() } }.Adapt<ParentDto>(StrictConfig()), typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Record_Destination_Is_Checked()
        {
            ShouldReport(() => new Dao().Adapt<RecordDto>(StrictConfig()), typeof(Dao), "Added", "AddedField");
            new Small { Id = 1, Name = "a" }.Adapt<RecordDto>(StrictConfig()).ShouldBe(new RecordDto(1, "a"));
            new Small { Id = 1, Name = "a" }.Adapt(new RecordDto(2, "b"), StrictConfig()).ShouldBe(new RecordDto(1, "a"));
        }

        [TestMethod]
        public void Constructor_Destination_Is_Checked()
        {
            ShouldReport(() => new Dao().Adapt<CtorDto>(StrictConfig()), typeof(Dao), "Added", "AddedField");

            //name has no property with the same name, it is used only by constructor
            var result = new Small { Id = 1, Name = "a" }.Adapt<CtorDto>(StrictConfig());
            result.Id.ShouldBe(1);
            result.Label.ShouldBe("a");
        }

        [TestMethod]
        public void Interface_Destination_Is_Checked()
        {
            ShouldReport(() => new Dao().Adapt<IReadOnlyDto>(StrictConfig()), typeof(Dao), "Added", "AddedField");
            new Small { Id = 1, Name = "a" }.Adapt<IReadOnlyDto>(StrictConfig()).Name.ShouldBe("a");
        }

        [TestMethod]
        public void Required_Members_Do_Not_Hide_Or_Cause_Errors()
        {
            ShouldReport(() => new Dao().Adapt<RequiredDto>(StrictConfig()), typeof(Dao), "Added", "AddedField");
            new Small { Id = 1, Name = "a" }.Adapt<RequiredDto>(StrictConfig()).Name.ShouldBe("a");
        }

        [TestMethod]
        public void Nullable_Struct_Source_Is_Checked()
        {
            ShouldReport(() => ((StructDao?)new StructDao()).Adapt<StructDao?, Dto>(StrictConfig()), typeof(StructDao), "Added");
        }

        [TestMethod]
        public void Derived_Source_Is_Checked()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<Small, Dto>().RequireSourceMemberDestination(true);
            ShouldReport(() => new DerivedSmall().Adapt<Dto>(config), typeof(DerivedSmall), "Added");
        }

        [TestMethod]
        public void Two_Ways_Is_Checked_In_Both_Directions()
        {
            var forward = StrictConfig();
            forward.NewConfig<Dao, Dto>().TwoWays();
            ShouldReport(() => new Dao().Adapt<Dto>(forward), typeof(Dao), "Added", "AddedField");

            var reverse = StrictConfig();
            reverse.NewConfig<Dto, Dao>().TwoWays();
            ShouldReport(() => new Dao().Adapt<Dto>(reverse), typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Two_Ways_Flattening_Is_Mapped()
        {
            var config = StrictConfig();
            config.NewConfig<Nested, Flat>().TwoWays();

            var flat = new Nested { Child = new Small { Id = 1, Name = "a" } }.Adapt<Flat>(config);
            flat.ChildName.ShouldBe("a");
            flat.Adapt<Nested>(config).Child.Name.ShouldBe("a");
        }

        [TestMethod]
        public void Custom_Mapping_Counts_As_Destination()
        {
            var config = StrictConfig();
            config.NewConfig<Dao, Dto>().Map(dest => dest.Name, src => src.Name + src.Added + src.AddedField);
            new Dao { Name = "a", Added = "b", AddedField = "c" }.Adapt<Dto>(config).Name.ShouldBe("abc");
        }

        [TestMethod]
        public void Mapping_To_Nested_Path_Counts_As_Destination()
        {
            var config = StrictConfig();
            config.NewConfig<Small, Nested>()
                .Map(dest => dest.Child.Id, src => src.Id)
                .Map(dest => dest.Child.Name, src => src.Name);
            new Small { Name = "a" }.Adapt<Nested>(config).Child.Name.ShouldBe("a");
        }

        [TestMethod]
        public void Mapping_To_Nested_Path_Does_Not_Hide_Member_Of_Nested_Source()
        {
            var config = StrictConfig();
            config.NewConfig<Outer, OuterDto>().Map(dest => dest.Child.Name, src => src.Added);
            ShouldReport(() => config.Compile(), typeof(OuterChild), "Added");
        }

        [TestMethod]
        public void Mapping_Member_To_Whole_Destination_Counts_As_Destination()
        {
            var config = StrictConfig();
            config.NewConfig<Nested, Dto>().Map(dest => dest, src => src.Child);
            new Nested { Child = new Small { Name = "a" } }.Adapt<Dto>(config).Name.ShouldBe("a");
        }

        [TestMethod]
        public void Mapping_Whole_Source_To_Nested_Member_Counts_As_Destination()
        {
            var config = new TypeAdapterConfig();
            config.NewConfig<Small, Nested>().RequireSourceMemberDestination(true).Map(dest => dest.Child, src => src);
            new Small { Id = 1, Name = "a" }.Adapt<Nested>(config).Child.Name.ShouldBe("a");

            var conditional = new TypeAdapterConfig();
            conditional.NewConfig<Small, Nested>().RequireSourceMemberDestination(true).Map(dest => dest.Child, src => src, src => src.Id > 0);
            new Small { Id = 1, Name = "a" }.Adapt<Nested>(conditional).Child.Name.ShouldBe("a");

            var incomplete = new TypeAdapterConfig();
            incomplete.NewConfig<Dao, Nested>().RequireSourceMemberDestination(true).Map(dest => dest.Child, src => src);
            ShouldReport(() => incomplete.Compile(), typeof(Dao), "Added", "AddedField");
        }

        [TestMethod]
        public void Construct_Using_Counts_As_Destination()
        {
            var config = StrictConfig();
            config.NewConfig<Dao, CtorDto>().ConstructUsing(src => new CtorDto(src.Id, src.Name + src.Added + src.AddedField));
            new Dao { Name = "a", Added = "b", AddedField = "c" }.Adapt<CtorDto>(config).Label.ShouldBe("abc");
        }

        [TestMethod]
        public void Name_Conventions_Are_Respected()
        {
            var config = StrictConfig();
            config.NewConfig<Snake, Dto>().NameMatchingStrategy(NameMatchingStrategy.Flexible);
            new Snake { id = 1, name = "a" }.Adapt<Dto>(config).Name.ShouldBe("a");
        }

        [TestMethod]
        public void Source_Member_Can_Be_Ignored()
        {
            StrictConfig().NewConfig<Dao, Dto>().Ignore("Added", "AddedField").Compile();
            StrictConfig().NewConfig<Dao, Dto>()
                .IgnoreMember((member, side) => side == MemberSide.Source && member.Name.StartsWith("Added")).Compile();
            StrictConfig().NewConfig<IgnoredDao, Dto>().Compile();
            StrictConfig().NewConfig<Dao, Dto>().IgnoreNonMapped(true).Map(dest => dest.Name, src => src.Name).Compile();
        }

        [TestMethod]
        public void Ignored_Destination_Member_Is_Not_Reported()
        {
            StrictConfig().NewConfig<Small, Dto>().Ignore(dest => dest.Name).Compile();
            StrictConfig().NewConfig<Small, IgnoredDto>().Compile();
            StrictConfig().NewConfig<Nested, Flat>().Ignore(dest => dest.ChildName, dest => dest.ChildId).Compile();
        }

        [TestMethod]
        public void Private_Destination_Member_Is_Not_A_Destination()
        {
            ShouldReport(() => StrictConfig().NewConfig<Small, PrivateDto>().Compile(), typeof(Small), "Name");
        }

        [TestMethod]
        public void Dictionaries_Are_Supported()
        {
            new Dictionary<string, object> { ["Name"] = "a", ["Other"] = "b" }.Adapt<Dto>(StrictConfig()).Name.ShouldBe("a");
            new Dao { Added = "b" }.Adapt<Dictionary<string, object>>(StrictConfig())["Added"].ShouldBe("b");
        }

        [TestMethod]
        public void Non_Public_Record_Members_Are_Not_Reported()
        {
            var config = StrictConfig();
            config.NewConfig<RecordDto, Dto>().EnableNonPublicMembers(true);
            new RecordDto(1, "a").Adapt<Dto>(config).Name.ShouldBe("a");
        }

        #region TestClasses

        public class Small
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public class DerivedSmall : Small
        {
            public string Added { get; set; }
        }

        public class Dao
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Added { get; set; }
            public string AddedField;
        }

        [AdaptTo(typeof(Dto), RequireSourceMemberDestination = true)]
        public class AttributeDao
        {
            public string Name { get; set; }
            public string Added { get; set; }
        }

        public class IgnoredDao
        {
            public string Name { get; set; }
            [AdaptIgnore(MemberSide.Source)]
            public string Added { get; set; }
        }

        public struct StructDao
        {
            public string Name { get; set; }
            public string Added { get; set; }
        }

        public class Snake
        {
            public int id { get; set; }
            public string name { get; set; }
        }

        public class Dto
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public class IgnoredDto
        {
            public int Id { get; set; }
            [AdaptIgnore]
            public string Name { get; set; }
        }

        public class PrivateDto
        {
            public int Id { get; set; }
            private string Name { get; set; }
        }

        public class RequiredDto
        {
            public int Id { get; set; }
            public required string Name { get; set; }
        }

        public record RecordDto(int Id, string Name);

        public class CtorDto
        {
            public CtorDto(int id, string name)
            {
                Id = id;
                Label = name;
            }

            public int Id { get; }
            public string Label { get; }
        }

        public interface IReadOnlyDto
        {
            int Id { get; }
            string Name { get; }
        }

        public class Parent
        {
            public List<Dao> Children { get; set; }
        }

        public class ParentDto
        {
            public List<Dto> Children { get; set; }
        }

        public class Nested
        {
            public Small Child { get; set; }
        }

        public class Flat
        {
            public int ChildId { get; set; }
            public string ChildName { get; set; }
        }

        public class OuterChild
        {
            public string Name { get; set; }
            public string Added { get; set; }
        }

        public class Outer
        {
            public string Added { get; set; }
            public OuterChild Child { get; set; }
        }

        public class OuterDto
        {
            public Small Child { get; set; }
        }

        #endregion
    }
}
