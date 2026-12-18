namespace FreelanceMarketplace.Exceptions;

public class RecordNotFoundException(string message) : MarketplaceException(message)
{
}