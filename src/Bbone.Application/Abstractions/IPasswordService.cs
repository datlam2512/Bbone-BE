using Bbone.Domain;

namespace Bbone.Application;

public interface IPasswordService
{
    string Hash(User user, string password);

    bool Verify(User user, string password);
}
