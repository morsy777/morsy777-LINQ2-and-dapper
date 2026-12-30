namespace LmsLinq.Responses;

public record StudentsAtRiskResponse(
    string StudentNumber,
    string CourseCode,
    string EnrollmentStatusCode,
    DateTime EnrolledAtUtc
);