namespace Bbone.Application;

public interface ITotp
{
    string NewSecret();

    bool Verify(string secret, string code, DateTimeOffset now);
}
