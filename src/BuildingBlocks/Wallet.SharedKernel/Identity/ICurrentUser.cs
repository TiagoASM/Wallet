namespace Wallet.SharedKernel.Identity;

/// <summary>
/// The user making the current request. Application code depends only on this; today it is filled from the
/// temporary X-User-Id header, later from the Keycloak token.
/// </summary>
public interface ICurrentUser
{
    string UserId { get; }
}
