namespace LmsLinq.Responses;

public record CourseSectionStatisticsResponse(
    string CourseCode,
    string BusiestSection,
    int BusiestSectionStudentsCount,
    string QuietestSection,
    int QuietestSectionStudentsCount
);