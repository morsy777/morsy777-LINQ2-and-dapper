namespace LmsDapper.Responses;

public record UserSearchResponse(
    long Id,
    string FirstName,
    byte Status,
    DateTime LastLoginAtUtc
);