namespace LmsLinq.Responses;

public record InstructorDetailsResponse(
    string FirstName,
    string LastName,
    string? AcademicTitle,
    int SectionsCount,
    int DifferentCoursesCount
);