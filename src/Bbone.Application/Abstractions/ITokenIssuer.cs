using Bbone.Domain;

namespace Bbone.Application;

public interface ITokenIssuer
{
    string AccessToken(User user, Session session);

    string RandomToken();

    string Hash(string token);
}
