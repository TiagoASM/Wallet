using Wallet.Ledger.Application.Abstractions;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Identity;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Application.Accounts.GetMyAccounts;

public sealed class GetMyAccountsHandler(ICurrentUser currentUser, IAccountQueries queries)
    : IQueryHandler<GetMyAccountsQuery, IReadOnlyList<AccountDto>>
{
    public async Task<Result<IReadOnlyList<AccountDto>>> Handle(GetMyAccountsQuery query, CancellationToken cancellationToken)
    {
        var accounts = await queries.GetByOwnerAsync(currentUser.UserId, cancellationToken);
        return Result.Success(accounts);
    }
}
