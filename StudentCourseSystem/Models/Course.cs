namespace StudentCourseSystem.Models;

public class Course
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Teacher { get; set; } = string.Empty;
    public int Capacity { get; set; } = 60;
    public int Enrolled { get; set; } = 0;
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
