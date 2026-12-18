namespace FreelanceMarketplace.Exceptions;

public class MarketplaceException : Exception
{
    public MarketplaceException(string message) : base(message) { }
    public MarketplaceException(string message, Exception innerException) : base(message, innerException) { }
}