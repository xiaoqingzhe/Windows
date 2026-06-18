using Microsoft.EntityFrameworkCore;
using StudentCourseSystem.Data;
using StudentCourseSystem.Services;

namespace StudentCourseSystem;

public partial class FormMain : Form
{
    private readonly CourseService _service;
    private readonly IDbContextFactory<AppDbContext> _factory;

    public FormMain()
    {
        InitializeComponent();
        _factory = new DbContextFactory();
        _service = new CourseService(_factory);

        // Ensure DB is created and seeded on startup
        Task.Run(async () =>
        {
            await using var ctx = await _factory.CreateDbContextAsync();
            await ctx.Database.EnsureCreatedAsync();
        }).GetAwaiter().GetResult();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        await RefreshCoursesAsync();
        await RefreshStudentsAsync();
        await RefreshEnrollmentsAsync();
        await RefreshStatsAsync();
    }

    // ======== Course Tab ========
    private async void btnAddCourse_Click(object? sender, EventArgs e)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        ctx.Courses.Add(new Models.Course
        {
            CourseCode = txtCourseCode.Text.Trim(),
            CourseName = txtCourseName.Text.Trim(),
            Teacher = txtTeacher.Text.Trim(),
            Capacity = (int)numCapacity.Value
        });
        await ctx.SaveChangesAsync();
        txtCourseCode.Clear(); txtCourseName.Clear(); txtTeacher.Clear();
        await RefreshCoursesAsync();
    }

    private async Task RefreshCoursesAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        dgvCourses.DataSource = await ctx.Courses.OrderBy(c => c.CourseCode).ToListAsync();
        FormatCourseGrid();
    }

    private void FormatCourseGrid()
    {
        if (dgvCourses.Columns.Count == 0) return;
        var cols = dgvCourses.Columns;
        cols["CourseId"]!.Visible = false;
        cols["Enrollments"]!.Visible = false;
        cols["CourseCode"]!.HeaderText = "课程代码";
        cols["CourseName"]!.HeaderText = "课程名称";
        cols["Teacher"]!.HeaderText = "任课教师";
        cols["Capacity"]!.HeaderText = "名额";
        cols["Enrolled"]!.HeaderText = "已选人数";
    }

    // ======== Student Tab ========
    private async void btnAddStudent_Click(object? sender, EventArgs e)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        ctx.Students.Add(new Models.Student
        {
            StudentNumber = txtStudentNumber.Text.Trim(),
            Name = txtStudentName.Text.Trim(),
            Class = txtStudentClass.Text.Trim()
        });
        await ctx.SaveChangesAsync();
        txtStudentNumber.Clear(); txtStudentName.Clear(); txtStudentClass.Clear();
        await RefreshStudentsAsync();
    }

    private async Task RefreshStudentsAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        dgvStudents.DataSource = await ctx.Students.OrderBy(s => s.StudentNumber).ToListAsync();
        if (dgvStudents.Columns.Count > 0)
        {
            dgvStudents.Columns["StudentId"]!.Visible = false;
            dgvStudents.Columns["Enrollments"]!.Visible = false;
            dgvStudents.Columns["StudentNumber"]!.HeaderText = "学号";
            dgvStudents.Columns["Name"]!.HeaderText = "姓名";
            dgvStudents.Columns["Class"]!.HeaderText = "班级";
        }

        // Update enrollment combos
        await using var ctx2 = await _factory.CreateDbContextAsync();
        var students = await ctx2.Students.OrderBy(s => s.StudentNumber).ToListAsync();
        cmbStudent.DataSource = null;
        cmbStudent.DataSource = students;
        cmbStudent.DisplayMember = "Name";
        cmbStudent.ValueMember = "StudentId";
    }

    // ======== Enrollment Tab ========
    private async Task RefreshEnrollmentsAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        var courses = await ctx.Courses.OrderBy(c => c.CourseCode).ToListAsync();
        cmbCourse.DataSource = null;
        cmbCourse.DataSource = courses;
        cmbCourse.DisplayMember = "CourseName";
        cmbCourse.ValueMember = "CourseId";

        dgvEnrollments.DataSource = await _service.QueryEnrollmentsAsync();
        if (dgvEnrollments.Columns.Count > 0)
        {
            dgvEnrollments.Columns["EnrollmentId"]!.Visible = false;
            dgvEnrollments.Columns["StudentId"]!.Visible = false;
            dgvEnrollments.Columns["CourseId"]!.Visible = false;
            dgvEnrollments.Columns["Student"]!.Visible = false;
            dgvEnrollments.Columns["Course"]!.Visible = false;
            dgvEnrollments.Columns["EnrollDate"]!.HeaderText = "选课日期";
            dgvEnrollments.Columns["Grade"]!.HeaderText = "成绩";
        }
    }

    private async void btnEnroll_Click(object? sender, EventArgs e)
    {
        if (cmbStudent.SelectedValue is not int sid || cmbCourse.SelectedValue is not int cid)
        {
            MessageBox.Show("请选择学生和课程", "提示");
            return;
        }

        btnEnroll.Enabled = false;
        var (success, msg) = await _service.EnrollAsync(sid, cid);
        btnEnroll.Enabled = true;

        MessageBox.Show(msg, success ? "选课成功" : "选课失败");
        if (success) await RefreshAllAsync();
    }

    private async void btnSetGrade_Click(object? sender, EventArgs e)
    {
        if (dgvEnrollments.SelectedRows.Count == 0)
        {
            MessageBox.Show("请先选择一条选课记录", "提示");
            return;
        }

        var row = dgvEnrollments.SelectedRows[0];
        int eid = (int)row.Cells["EnrollmentId"].Value;
        double grade = (double)numGrade.Value;

        var (success, msg) = await _service.SetGradeAsync(eid, grade);
        MessageBox.Show(msg, success ? "成绩录入" : "错误");
        if (success) await RefreshAllAsync();
    }

    // ======== Stats Tab ========
    private async Task RefreshStatsAsync()
    {
        dgvStats.DataSource = await _service.GetCourseStatsAsync();
        if (dgvStats.Columns.Count > 0)
        {
            dgvStats.Columns["CourseName"]!.HeaderText = "课程名称";
            dgvStats.Columns["EnrollCount"]!.HeaderText = "选课人数";
            dgvStats.Columns["AvgGrade"]!.HeaderText = "平均成绩";
            dgvStats.Columns["PassRate"]!.HeaderText = "通过率(%)";
        }
    }

    // ======== Form Designer (generated by Claude Code assistance) ========
    private TabControl tabControl = null!;
    private TabPage tabCourse = null!, tabStudent = null!, tabEnroll = null!, tabStats = null!;
    private DataGridView dgvCourses = null!, dgvStudents = null!, dgvEnrollments = null!, dgvStats = null!;
    private TextBox txtCourseCode = null!, txtCourseName = null!, txtTeacher = null!;
    private TextBox txtStudentNumber = null!, txtStudentName = null!, txtStudentClass = null!;
    private NumericUpDown numCapacity = null!, numGrade = null!;
    private Button btnAddCourse = null!, btnAddStudent = null!, btnEnroll = null!, btnSetGrade = null!;
    private ComboBox cmbStudent = null!, cmbCourse = null!;
    private Label lblCourseInfo = null!, lblStudentInfo = null!, lblEnrollInfo = null!;

    private void InitializeComponent()
    {
        this.Text = "学生课程管理系统 — Student Course Management System";
        this.Size = new Size(920, 620);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Font = new Font("Microsoft YaHei", 9F);

        tabControl = new TabControl { Dock = DockStyle.Fill };

        // ============ Tab 1: Course Management ============
        tabCourse = new TabPage { Text = "课程管理", Padding = new Padding(10) };

        var pnlCourseTop = new Panel { Dock = DockStyle.Top, Height = 140, Padding = new Padding(5) };
        lblCourseInfo = new Label { Text = "添加新课程：", Location = new Point(10, 10), Size = new Size(80, 25), TextAlign = ContentAlignment.MiddleRight };
        txtCourseCode = new TextBox { Location = new Point(95, 10), Size = new Size(100, 25), PlaceholderText = "课程代码" };
        txtCourseName = new TextBox { Location = new Point(200, 10), Size = new Size(140, 25), PlaceholderText = "课程名称" };
        txtTeacher = new TextBox { Location = new Point(345, 10), Size = new Size(100, 25), PlaceholderText = "任课教师" };
        numCapacity = new NumericUpDown { Location = new Point(450, 10), Size = new Size(60, 25), Minimum = 10, Maximum = 200, Value = 60 };
        btnAddCourse = new Button { Text = "添加课程", Location = new Point(520, 8), Size = new Size(90, 28), BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnAddCourse.FlatAppearance.BorderSize = 0;
        btnAddCourse.Click += btnAddCourse_Click;
        pnlCourseTop.Controls.AddRange([lblCourseInfo, txtCourseCode, txtCourseName, txtTeacher, numCapacity, btnAddCourse]);

        dgvCourses = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        dgvCourses.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
        dgvCourses.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(33, 150, 243);
        dgvCourses.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvCourses.RowTemplate.Height = 28;

        tabCourse.Controls.Add(dgvCourses);
        tabCourse.Controls.Add(pnlCourseTop);

        // ============ Tab 2: Student Management ============
        tabStudent = new TabPage { Text = "学生管理", Padding = new Padding(10) };

        var pnlStudentTop = new Panel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(5) };
        lblStudentInfo = new Label { Text = "添加新学生：", Location = new Point(10, 10), Size = new Size(80, 25), TextAlign = ContentAlignment.MiddleRight };
        txtStudentNumber = new TextBox { Location = new Point(95, 10), Size = new Size(120, 25), PlaceholderText = "学号" };
        txtStudentName = new TextBox { Location = new Point(220, 10), Size = new Size(100, 25), PlaceholderText = "姓名" };
        txtStudentClass = new TextBox { Location = new Point(325, 10), Size = new Size(130, 25), PlaceholderText = "班级" };
        btnAddStudent = new Button { Text = "添加学生", Location = new Point(460, 8), Size = new Size(90, 28), BackColor = Color.FromArgb(76, 175, 80), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnAddStudent.FlatAppearance.BorderSize = 0;
        btnAddStudent.Click += btnAddStudent_Click;
        pnlStudentTop.Controls.AddRange([lblStudentInfo, txtStudentNumber, txtStudentName, txtStudentClass, btnAddStudent]);

        dgvStudents = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        dgvStudents.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
        dgvStudents.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(76, 175, 80);
        dgvStudents.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvStudents.RowTemplate.Height = 28;

        tabStudent.Controls.Add(dgvStudents);
        tabStudent.Controls.Add(pnlStudentTop);

        // ============ Tab 3: Enrollment ============
        tabEnroll = new TabPage { Text = "选课管理", Padding = new Padding(10) };

        var pnlEnrollTop = new Panel { Dock = DockStyle.Top, Height = 130, Padding = new Padding(5) };
        lblEnrollInfo = new Label { Text = "学生选课：", Location = new Point(10, 15), Size = new Size(70, 25), TextAlign = ContentAlignment.MiddleRight };
        cmbStudent = new ComboBox { Location = new Point(85, 15), Size = new Size(120, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        cmbCourse = new ComboBox { Location = new Point(210, 15), Size = new Size(160, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        btnEnroll = new Button { Text = "选课", Location = new Point(380, 13), Size = new Size(80, 28), BackColor = Color.FromArgb(255, 152, 0), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnEnroll.FlatAppearance.BorderSize = 0;
        btnEnroll.Click += btnEnroll_Click;
        var lblGrade = new Label { Text = "录入成绩：", Location = new Point(10, 50), Size = new Size(70, 25), TextAlign = ContentAlignment.MiddleRight };
        numGrade = new NumericUpDown { Location = new Point(85, 50), Size = new Size(70, 25), Minimum = 0, Maximum = 100, DecimalPlaces = 1, Value = 85 };
        btnSetGrade = new Button { Text = "录入", Location = new Point(160, 48), Size = new Size(70, 28), BackColor = Color.FromArgb(156, 39, 176), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnSetGrade.FlatAppearance.BorderSize = 0;
        btnSetGrade.Click += btnSetGrade_Click;
        pnlEnrollTop.Controls.AddRange([lblEnrollInfo, cmbStudent, cmbCourse, btnEnroll, lblGrade, numGrade, btnSetGrade]);

        dgvEnrollments = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        dgvEnrollments.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
        dgvEnrollments.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(255, 152, 0);
        dgvEnrollments.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvEnrollments.RowTemplate.Height = 28;

        tabEnroll.Controls.Add(dgvEnrollments);
        tabEnroll.Controls.Add(pnlEnrollTop);

        // ============ Tab 4: Statistics ============
        tabStats = new TabPage { Text = "成绩统计", Padding = new Padding(10) };

        dgvStats = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, ReadOnly = true, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        dgvStats.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
        dgvStats.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(96, 125, 139);
        dgvStats.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvStats.RowTemplate.Height = 28;

        tabStats.Controls.Add(dgvStats);

        // ============ Assemble ============
        tabControl.TabPages.AddRange([tabCourse, tabStudent, tabEnroll, tabStats]);
        this.Controls.Add(tabControl);
    }
}

/// <summary>
/// Factory for creating DbContext instances (used by DI-less WinForm).
/// </summary>
public class DbContextFactory : IDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext() => new AppDbContext();
}
