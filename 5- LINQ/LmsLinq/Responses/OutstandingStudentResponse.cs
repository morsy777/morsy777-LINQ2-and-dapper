namespace LmsLinq.Responses;

public record OutstandingStudentResponse(
    string StudentNumber,
    string FirstName,
    string LastName,
    int InvoicesCount,
    decimal? Owed
);
