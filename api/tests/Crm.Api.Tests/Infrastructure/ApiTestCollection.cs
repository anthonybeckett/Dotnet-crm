namespace Crm.Api.Tests.Infrastructure;

[CollectionDefinition(Name)]
public class ApiTestCollection : ICollectionFixture<CrmApiFactory>
{
    public const string Name = "API Integration Tests";
}