namespace LmsDapper.Responses;

public record NewCourseResponse(
    string Code,
    string Title,
    decimal CreditHours
);
