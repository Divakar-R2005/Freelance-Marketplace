namespace FreelanceMarketplace.Exceptions;

public class InsufficientFundsException(string message) : MarketplaceException(message)
{
}