using Microsoft.EntityFrameworkCore;
using StudentCourseSystem.Models;

namespace StudentCourseSystem.Data;

public class AppDbContext : DbContext
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    private readonly string _dbPath;

    public AppDbContext()
    {
        _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CourseSystem.db");
    }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
            options.UseSqlite($"Data Source={_dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Enrollment>()
            .HasIndex(e => new { e.StudentId, e.CourseId })
            .IsUnique();

        modelBuilder.Entity<Course>().HasData(
            new Course { CourseId = 1, CourseCode = "CS101", CourseName = "C程序设计", Teacher = "张老师", Capacity = 60 },
            new Course { CourseId = 2, CourseCode = "CS102", CourseName = "数据结构", Teacher = "李老师", Capacity = 50 },
            new Course { CourseId = 3, CourseCode = "CS201", CourseName = "数据库原理", Teacher = "王老师", Capacity = 45 },
            new Course { CourseId = 4, CourseCode = "CS301", CourseName = "操作系统", Teacher = "赵老师", Capacity = 40 }
        );

        modelBuilder.Entity<Student>().HasData(
            new Student { StudentId = 1, StudentNumber = "2024001", Name = "张三", Class = "软件工程2401" },
            new Student { StudentId = 2, StudentNumber = "2024002", Name = "李四", Class = "软件工程2401" }
        );
    }
}
