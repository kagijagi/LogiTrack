namespace LogiTrack.API.Contracts;

public sealed record RegisteredUserResponse(Guid Id, string Name, string Email);
public sealed record LoginResponse(string AccessToken);
