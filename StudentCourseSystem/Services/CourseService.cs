using Microsoft.EntityFrameworkCore;
using StudentCourseSystem.Data;
using StudentCourseSystem.Models;

namespace StudentCourseSystem.Services;

/// <summary>
/// Core business service — student enrollment with transactional integrity.
/// Designed for TDD: all methods return clear (Success, Message) tuples.
/// </summary>
public class CourseService
{
    private readonly IDbContextFactory<AppDbContext> _factory;

    public CourseService(IDbContextFactory<AppDbContext> factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Enroll a student in a course. Atomic operation: decrement capacity + create enrollment.
    /// </summary>
    public async Task<(bool Success, string Message)> EnrollAsync(int studentId, int courseId)
    {
        await using var ctx = await _factory.CreateDbContextAsync();

        // Validate course exists and has capacity
        var course = await ctx.Courses.FindAsync(courseId);
        if (course is null)
            return (false, "课程不存在");
        if (course.Enrolled >= course.Capacity)
            return (false, $"选课失败：名额已满（{course.Capacity}/{course.Capacity}）");

        // Validate student exists
        var student = await ctx.Students.FindAsync(studentId);
        if (student is null)
            return (false, "学生不存在");

        // Prevent duplicate enrollment
        bool exists = await ctx.Enrollments
            .AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId);
        if (exists)
            return (false, "已选过该课程，不能重复选择");

        // Atomic transaction
        await using var tx = await ctx.Database.BeginTransactionAsync();
        try
        {
            course.Enrolled++;
            ctx.Entry(course).Property(c => c.Enrolled).IsModified = true;

            ctx.Enrollments.Add(new Enrollment
            {
                StudentId = studentId,
                CourseId = courseId,
                Grade = null,
                EnrollDate = DateTime.Now
            });

            await ctx.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"{student.Name} 选课成功：{course.CourseName}（剩余名额：{course.Capacity - course.Enrolled}）");
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return (false, "选课失败：数据约束冲突");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return (false, $"选课失败：{ex.Message}");
        }
    }

    /// <summary>
    /// Update grade for an enrollment.
    /// </summary>
    public async Task<(bool, string)> SetGradeAsync(int enrollmentId, double grade)
    {
        if (grade < 0 || grade > 100)
            return (false, "成绩必须在0-100之间");

        await using var ctx = await _factory.CreateDbContextAsync();
        var enrollment = await ctx.Enrollments.FindAsync(enrollmentId);
        if (enrollment is null)
            return (false, "选课记录不存在");

        enrollment.Grade = grade;
        await ctx.SaveChangesAsync();
        return (true, "成绩录入成功");
    }

    /// <summary>
    /// Query enrollments with optional filters and eager-loading.
    /// </summary>
    public async Task<List<Enrollment>> QueryEnrollmentsAsync(
        string? studentName = null, string? courseName = null, double? minGrade = null)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        IQueryable<Enrollment> query = ctx.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course);

        if (!string.IsNullOrWhiteSpace(studentName))
            query = query.Where(e => e.Student!.Name.Contains(studentName));
        if (!string.IsNullOrWhiteSpace(courseName))
            query = query.Where(e => e.Course!.CourseName.Contains(courseName));
        if (minGrade.HasValue)
            query = query.Where(e => e.Grade >= minGrade.Value);

        return await query.OrderByDescending(e => e.EnrollDate).ToListAsync();
    }

    /// <summary>
    /// Get available courses with remaining capacity.
    /// </summary>
    public async Task<List<Course>> GetAvailableCoursesAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        return await ctx.Courses
            .Where(c => c.Enrolled < c.Capacity)
            .OrderBy(c => c.CourseCode)
            .ToListAsync();
    }

    /// <summary>
    /// Course statistics: enrollment count, average/max grade, pass rate.
    /// </summary>
    public async Task<List<CourseStats>> GetCourseStatsAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        return await ctx.Courses.Select(c => new CourseStats
        {
            CourseName = c.CourseName,
            EnrollCount = c.Enrolled,
            AvgGrade = c.Enrollments.Any(e => e.Grade.HasValue)
                ? Math.Round(c.Enrollments.Where(e => e.Grade.HasValue).Average(e => e.Grade!.Value), 1)
                : 0,
            PassRate = c.Enrollments.Any(e => e.Grade.HasValue)
                ? Math.Round(c.Enrollments.Count(e => e.Grade >= 60) * 100.0
                    / c.Enrollments.Count(e => e.Grade.HasValue), 1)
                : 0
        }).ToListAsync();
    }
}

public class CourseStats
{
    public string CourseName { get; set; } = string.Empty;
    public int EnrollCount { get; set; }
    public double AvgGrade { get; set; }
    public double PassRate { get; set; }
}
