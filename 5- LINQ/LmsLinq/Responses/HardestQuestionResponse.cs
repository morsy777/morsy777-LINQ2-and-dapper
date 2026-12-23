namespace LmsLinq.Responses;

public record HardestQuestionResponse(
    long Id,
    string Prompt,
    int Answers,
    double CorrectPercentage
);