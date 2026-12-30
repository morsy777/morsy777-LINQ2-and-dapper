using System.Reflection;

namespace LmsLinq.Responses;

public record AiCourseResponse(
    string Code,
    string Title,
    decimal CreditHours,
    int PublishedModulesCount
);