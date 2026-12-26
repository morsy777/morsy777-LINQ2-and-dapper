namespace LmsDapper.Responses;

public record SectionResponse(
    string SectionCode,
    string Code,
    string Title,
    int StudentsCount
);