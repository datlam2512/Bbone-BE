namespace Bbone.Application;

public sealed record AddressInput(string Recipient, string Phone, string FullAddress, bool IsDefault, Guid? Version);
