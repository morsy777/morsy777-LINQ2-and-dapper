namespace LmsLinq.Responses;

public record StudentCourseRetakeResponse(
    string StudentNumber,
    string CourseCode,
    string PassedIn,
    string FailedIn,
    decimal? PassingScore
);