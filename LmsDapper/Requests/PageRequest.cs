namespace LmsDapper.Requests;

public record PageRequest(
    int Offset,
    int PageSize
);