namespace LmsDapper.Responses;

public record TermStats(
    string Term,
    int Enrolled,
    int Completed,
    int Failed,
    decimal AverageScore
);