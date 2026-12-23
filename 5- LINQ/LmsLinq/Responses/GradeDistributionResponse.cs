namespace LmsLinq.Responses;

public record GradeDistributionResponse(
    string Grade,
    int Students,
    decimal Percent
);