namespace FreelanceMarketplace.Exceptions;

public class ValidationException(string message) : MarketplaceException(message)
{
}