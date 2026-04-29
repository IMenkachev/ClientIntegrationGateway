namespace ClientIntegrationGateway.Application.Customers;

public enum CustomerDataSource
{
    Legacy = 1,
    CacheFresh = 2,
    CacheStale = 3
}