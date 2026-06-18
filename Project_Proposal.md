# Project Proposal: Student Course Management System

## 1. Project Background

This project is a **Windows desktop application** developed for the Windows Programming course assignment. It implements a **Student Course Management System** that allows students to browse courses, enroll in courses, and teachers to manage grades. The system demonstrates core WinForm + database development skills learned throughout the course.

## 2. Functional Requirements

| Module | Features |
|--------|----------|
| **Course Management** | Add courses with code, name, teacher, and capacity |
| **Student Management** | Register students with ID, name, and class |
| **Enrollment** | Enroll students in courses (with capacity check and duplicate prevention), enter grades |
| **Statistics** | View per-course enrollment count, average grade, and pass rate |

**Business Rules:**
- A student cannot enroll in the same course twice
- Enrollment fails when course capacity is full
- Grade must be between 0-100
- Enrollment and grade entry are atomic operations (transaction-protected)

## 3. Technology Selection

| Technology | Rationale |
|------------|-----------|
| **WinForm (.NET 9.0)** | Course requirement; mature desktop UI framework |
| **Entity Framework Core 9.0** | Modern ORM with LINQ support; Code First approach |
| **SQLite** | Zero-install embedded database; ideal for desktop apps |
| **xUnit** | Industry-standard .NET testing framework for TDD |

**Why SQLite over SQL Server?**
- No installation required — self-contained in the app
- Perfect for single-user desktop applications
- EF Core provider is mature and well-supported

## 4. System Architecture

```
Presentation Layer (WinForm)
    └── FormMain.cs (TabControl with 4 tabs)

Business Logic Layer
    └── Services/CourseService.cs (enrollment, grading, queries)

Data Access Layer
    └── Data/AppDbContext.cs (EF Core DbContext)
        ├── Models/Student.cs
        ├── Models/Course.cs
        └── Models/Enrollment.cs

Database
    └── SQLite (CourseSystem.db)
```

**Design Patterns:**
- **Repository-like Service**: CourseService encapsulates all business logic
- **DbFactory Pattern**: IDbContextFactory<AppDbContext> enables proper context lifetime management
- **RDD (Requirements-Driven Development)**: Requirements defined first → Design → Implementation
- **TDD (Test-Driven Development)**: 9 tests written covering all business rules before/during implementation

## 5. Development Environment

| Item | Version/Value |
|------|---------------|
| .NET SDK | 9.0.313 |
| IDE | Visual Studio Code / Claude Code assisted |
| Target Framework | net9.0-windows |
| Database | SQLite (via Microsoft.EntityFrameworkCore.Sqlite 9.0.14) |
| Test Framework | xUnit 2.9.2 |
| OS | Windows 11 |

## 6. Repository

**Clone address:** https://github.com/xiaoqingzhe/Windows.git

```bash
git clone https://github.com/xiaoqingzhe/Windows.git
cd Windows
dotnet restore
dotnet build
dotnet test
dotnet run --project StudentCourseSystem
```
