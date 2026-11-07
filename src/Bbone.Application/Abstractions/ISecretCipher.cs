namespace Bbone.Application;

public interface ISecretCipher
{
    string Protect(string value);

    string Unprotect(string value);
}
