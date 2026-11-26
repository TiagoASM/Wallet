using Microsoft.AspNetCore.Routing;

namespace Wallet.Web;

/// <summary>One HTTP endpoint per class. Implementations are found and mapped automatically by <see cref="EndpointExtensions"/>.</summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
