namespace LmsLinq.Responses;

public record ExamHallSeatingResponse(
    int HallNumber,
    int StudentsCount,
    string FirstStudentNumber,
    string LastStudentNumber
);