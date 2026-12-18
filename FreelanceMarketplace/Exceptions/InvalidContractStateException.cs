namespace FreelanceMarketplace.Exceptions;

public class InvalidContractStateException(string message) : MarketplaceException(message)
{
}