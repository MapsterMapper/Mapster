using Mapster.EFCore.Tests.Models;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Mapster.EFCore.Tests
{
    [TestClass]
    public class EFCoreTest
    {
        [TestMethod]
        public void TestFindObject()
        {
            var options = new DbContextOptionsBuilder<SchoolContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            var context = new SchoolContext(options);
            DbInitializer.Initialize(context);

            var dto = new StudentDto
            {
                ID = 7,
                Enrollments = new List<EnrollmentItemDto>
                {
                    new EnrollmentItemDto
                    {
                        EnrollmentID = 12,
                        Grade = Grade.F,
                    }
                }
            };
            var poco = context.Students.Include(it => it.Enrollments)
                .First(it => it.ID == dto.ID);

            dto.BuildAdapter()
                .EntityFromContext(context)
                .AdaptTo(poco);

            var first = poco.Enrollments.First();
            first.CourseID.ShouldBe(3141);
            first.Grade.ShouldBe(Grade.F);
        }

        [TestMethod]
        public async Task TestFindSingleObjectUsingProjectToType()
        {
            var options = new DbContextOptionsBuilder<SchoolContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            var context = new SchoolContext(options);
            DbInitializer.Initialize(context);

            var mapsterInstance = new Mapper();

            var query = context.Students.Where(s => s.ID == 1);

            async Task<StudentDto> FirstExecute() =>
                await mapsterInstance.From(query)
                    .ProjectToType<StudentDto>()
                    .FirstOrDefaultAsync();

            await Should.NotThrowAsync(async () =>
            {
                var first = await FirstExecute();

                first.ShouldNotBeNull();
                first.ID.ShouldBe(1);
                first.LastName.ShouldBe("Alexander");
            });
        }

        [TestMethod]
        public void MapperInstance_From_OrderBy()
        {
            var options = new DbContextOptionsBuilder<SchoolContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            var context = new SchoolContext(options);
            DbInitializer.Initialize(context);

            var mapsterInstance = new Mapper();

            var query = context.Students.Include(it => it.Enrollments);
            var orderedQuery = mapsterInstance.From(query)
                .ProjectToType<StudentDto>()
                .OrderBy(s => s.LastName);

            var first = orderedQuery.First();
            first.LastName.ShouldBe("Alexander");

            var last = orderedQuery.Last();
            last.LastName.ShouldBe("Olivetto");
        }

        [TestMethod]
        public void MergeIncludeWhenUsingEFCoreProjectToType()
        {
            var options = new DbContextOptionsBuilder<SchoolContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            var context = new SchoolContext(options);
            DbInitializer.Initialize(context);

            var mapsterInstance = new Mapper();

            var query = context.Students
                .Include(x => x.Enrollments.OrderByDescending(x => x.StudentID).Take(1))
                .EFCoreProjectToType<StudentDto>();

            var first = query.First();

            first.Enrollments.Count.ShouldBe(1);
            first.LastName.ShouldBe("Alexander");
        }

        /// <summary>
        /// https://github.com/MapsterMapper/Mapster/issues/875
        /// </summary>
        [TestMethod]
        public void NotMemberNameEFCoreProjectToType_not_Error()
        {
            var options = new DbContextOptionsBuilder<SchoolContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            var context = new SchoolContext(options);
            DbInitializer.Initialize(context);

            var config = new TypeAdapterConfig();

                config
                    .NewConfig<Student, StudentDto>()
                    .Map(dest => dest.LastName, src => src.GetLastName());
   
            Should.NotThrow(() =>
            {
                var query = context.Students
               .Include(x => x.Enrollments.OrderByDescending(x => x.StudentID).Take(1))
               .EFCoreProjectToType<StudentDto>(config);
            });

        }

        /// <summary>
        /// https://github.com/MapsterMapper/Mapster/issues/881
        /// </summary>
        [TestMethod]
        public void RecordsEFCoreProjectToType_not_Error()
        {
            var options = new DbContextOptionsBuilder<SchoolContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            var context = new SchoolContext(options);
            DbInitializer.Initialize(context);


            Should.NotThrow(() =>
            {
                var query = context.Students
                .Include(x => x.Enrollments.OrderByDescending(x => x.StudentID).Take(1))
                .EFCoreProjectToType<StudentRecordDto>();

                var first = query.First();

                first.Enrollments.Count.ShouldBe(1);
                first.LastName.ShouldBe("Alexander");

            });

        }

        [TestMethod]
        public void ProjectToType_Converts_Collections_With_Same_Element_Type()
        {
            var options = new DbContextOptionsBuilder<BlogContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            using var context = new BlogContext(options);
            context.Blogs.AddRange(
                new Blog { Id = 1, Tags = new[] { "a" }, Posts = new HashSet<Post> { new Post { Title = "first" } } },
                new Blog { Id = 2, Tags = new[] { "a", "b" }, Posts = new HashSet<Post> { new Post { Title = "second" }, new Post { Title = "third" } } },
                new Blog { Id = 3, Tags = new string[0], Posts = new HashSet<Post>() });
            context.SaveChanges();

            var query = context.Blogs.AsNoTracking().ProjectToType<BlogDto>(new TypeAdapterConfig());

            var blogs = query.Where(x => x.Posts.Any()).OrderByDescending(x => x.Posts.Count).ToList();
            blogs.Select(x => x.Id).ShouldBe(new[] { 2, 1 });
            blogs[0].Tags.ShouldBe(new[] { "a", "b" });
            blogs[0].Posts.Select(x => x.Title).ShouldBe(new[] { "second", "third" }, ignoreOrder: true);

            query.Single(x => x.Posts.Any(p => p.Title == "first")).Id.ShouldBe(1);
        }
    }

    public class BlogContext : DbContext
    {
        public BlogContext(DbContextOptions<BlogContext> options) : base(options) { }

        public DbSet<Blog> Blogs { get; set; }
    }

    public class Blog
    {
        public int Id { get; set; }
        public string[] Tags { get; set; }
        public HashSet<Post> Posts { get; set; }
    }

    public class Post
    {
        public int Id { get; set; }
        public string Title { get; set; }
    }

    public class BlogDto
    {
        public int Id { get; set; }
        public List<string> Tags { get; set; }
        public List<Post> Posts { get; set; }
    }


    public record StudentRecordDto
    {
        public int ID { get; set; }
        public string LastName { get; set; }
        public ICollection<EnrollmentItemDto> Enrollments { get; set; }
    }

    public class StudentDto
    {
        public int ID { get; set; }
        public string LastName { get; set; }
        public ICollection<EnrollmentItemDto> Enrollments { get; set; }
    }

    public class EnrollmentItemDto
    {
        public int EnrollmentID { get; set; }
        public Grade? Grade { get; set; }
    }
}
