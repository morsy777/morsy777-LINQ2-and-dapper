namespace LmsLinq.Responses;

public record RecommendedProgramCoursesResponse(
    byte? RecommendedTerm,
    string CourseCode,
    string CourseTitle
);