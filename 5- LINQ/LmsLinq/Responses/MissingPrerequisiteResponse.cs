namespace LmsLinq.Responses;

public record MissingPrerequisiteResponse(
    string StudentNumber,
    string CourseCode,
    string PrerequisiteCourseCode,
    decimal MinimumGradePercent
);
