namespace LogiTrack.Core.Abstractions;

public interface IJwtProvider
{
    string Generate(Guid userId, IEnumerable<string> roles);
}
