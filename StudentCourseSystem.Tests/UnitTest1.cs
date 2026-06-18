using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudentCourseSystem.Data;
using StudentCourseSystem.Services;

namespace StudentCourseSystem.Tests;

/// <summary>
/// TDD test suite for CourseService — enrollment business logic.
/// Uses a temp file-based SQLite for reliable test isolation.
/// </summary>
public class CourseServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly CourseService _service;
    private readonly string _dbFile;

    public CourseServiceTests()
    {
        // Temp file-based DB for test isolation (avoids in-memory lifetime issues)
        _dbFile = Path.GetTempFileName() + ".test.db";
        File.Copy(Path.GetTempFileName(), _dbFile, true);

        _connection = new SqliteConnection($"Data Source={_dbFile}");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _factory = new TestDbContextFactory(options);

        // Create schema and seed
        using var ctx = _factory.CreateDbContext();
        ctx.Database.EnsureCreated();
        // EnsureCreated with seed data is handled by AppDbContext.OnModelCreating
        // But we need to add seed data manually since we're using a custom connection
        if (!ctx.Courses.Any())
        {
            ctx.Courses.AddRange(
                new Models.Course { CourseCode = "CS101", CourseName = "C程序设计", Teacher = "张老师", Capacity = 60 },
                new Models.Course { CourseCode = "CS102", CourseName = "数据结构", Teacher = "李老师", Capacity = 50 },
                new Models.Course { CourseCode = "CS201", CourseName = "数据库原理", Teacher = "王老师", Capacity = 45 },
                new Models.Course { CourseCode = "CS301", CourseName = "操作系统", Teacher = "赵老师", Capacity = 40 }
            );
            ctx.Students.AddRange(
                new Models.Student { StudentNumber = "2024001", Name = "张三", Class = "软件工程2401" },
                new Models.Student { StudentNumber = "2024002", Name = "李四", Class = "软件工程2401" }
            );
            ctx.SaveChanges();
        }

        _service = new CourseService(_factory);
    }

    public void Dispose()
    {
        _connection?.Close();
        _connection?.Dispose();
        if (File.Exists(_dbFile))
        {
            try { File.Delete(_dbFile); } catch { }
        }
    }

    [Fact]
    public async Task EnrollAsync_ValidStudentAndCourse_ReturnsSuccess()
    {
        var (success, message) = await _service.EnrollAsync(1, 1);
        Assert.True(success);
        Assert.Contains("选课成功", message);
    }

    [Fact]
    public async Task EnrollAsync_DuplicateEnrollment_ReturnsFailure()
    {
        await _service.EnrollAsync(1, 1);
        var (success, message) = await _service.EnrollAsync(1, 1);
        Assert.False(success);
        Assert.Contains("已选过", message);
    }

    [Fact]
    public async Task EnrollAsync_FullCourse_ReturnsFailure()
    {
        using var ctx = _factory.CreateDbContext();
        var course = await ctx.Courses.FirstAsync(c => c.CourseId == 1);
        course.Capacity = 0;
        course.Enrolled = 0;
        await ctx.SaveChangesAsync();

        var (success, message) = await _service.EnrollAsync(1, 1);
        Assert.False(success);
        Assert.Contains("名额已满", message);
    }

    [Fact]
    public async Task EnrollAsync_NonexistentStudent_ReturnsFailure()
    {
        var (success, message) = await _service.EnrollAsync(999, 1);
        Assert.False(success);
        Assert.Contains("学生不存在", message);
    }

    [Fact]
    public async Task EnrollAsync_TransactionalIntegrity()
    {
        var (success, _) = await _service.EnrollAsync(1, 999);
        Assert.False(success);
        using var ctx = _factory.CreateDbContext();
        var count = await ctx.Enrollments.CountAsync(e => e.StudentId == 1);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task SetGradeAsync_Valid_ReturnsSuccess()
    {
        await _service.EnrollAsync(1, 1);
        var (success, _) = await _service.SetGradeAsync(1, 85.5);
        Assert.True(success);
        using var ctx = _factory.CreateDbContext();
        var e = await ctx.Enrollments.FindAsync(1);
        Assert.Equal(85.5, e!.Grade);
    }

    [Fact]
    public async Task SetGradeAsync_OutOfRange_Fails()
    {
        await _service.EnrollAsync(1, 1);
        var (success, message) = await _service.SetGradeAsync(1, 150);
        Assert.False(success);
        Assert.Contains("0-100", message);
    }

    [Fact]
    public async Task QueryEnrollmentsAsync_FilterByName()
    {
        await _service.EnrollAsync(1, 1);
        await _service.EnrollAsync(2, 2);
        var results = await _service.QueryEnrollmentsAsync(studentName: "张三");
        Assert.All(results, e => Assert.Equal("张三", e.Student!.Name));
    }

    [Fact]
    public async Task GetCourseStatsAsync_ReturnsCorrectCount()
    {
        await _service.EnrollAsync(1, 1);
        await _service.EnrollAsync(2, 2);
        var stats = await _service.GetCourseStatsAsync();
        Assert.True(stats.Count >= 4);
    }
}

public class TestDbContextFactory : IDbContextFactory<AppDbContext>
{
    private readonly DbContextOptions<AppDbContext> _options;
    public TestDbContextFactory(DbContextOptions<AppDbContext> options) { _options = options; }
    public AppDbContext CreateDbContext() => new AppDbContext(_options);
}
