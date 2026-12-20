namespace BuyerPortal.Domain.Orders;

public sealed record Buyer
{
    public string Name { get; }
    public string Inn { get; }
    public string Kpp { get; }
    public string Address { get; }
    public string Email { get; }

    public Buyer(string name, string inn, string kpp, string address, string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(inn);
        ArgumentException.ThrowIfNullOrWhiteSpace(kpp);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        Name = name.Trim();
        Inn = inn.Trim();
        Kpp = kpp.Trim();
        Address = address.Trim();
        Email = email.Trim();
    }
}
