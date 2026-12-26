namespace LmsDapper.Responses;

public record CourseResponse(
    string Code,
    string Title,
    decimal CreditHours,
    string DepartmentCode
);
