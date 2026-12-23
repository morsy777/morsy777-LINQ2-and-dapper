namespace LmsLinq.Responses;

public record DepartmentReportResponse(
    string Term,
    string Department,
    int Graded,
    decimal? AverageScore
);