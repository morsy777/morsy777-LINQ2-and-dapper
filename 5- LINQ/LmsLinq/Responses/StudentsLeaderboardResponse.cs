namespace LmsLinq.Responses;

public record StudentsLeaderboardResponse(
    int Rank,
    string StudentNumber,
    string FullName,
    decimal? Gpa
);   