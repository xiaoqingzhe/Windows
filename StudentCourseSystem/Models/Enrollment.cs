namespace StudentCourseSystem.Models;

public class Enrollment
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public double? Grade { get; set; }
    public DateTime EnrollDate { get; set; } = DateTime.Now;
    public Student? Student { get; set; }
    public Course? Course { get; set; }
}
