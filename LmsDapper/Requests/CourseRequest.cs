namespace LmsDapper.Requests;

public record CourseRequest(
    int DepartmentId,
    string Code,
    string Title,
    int CreditHours
);