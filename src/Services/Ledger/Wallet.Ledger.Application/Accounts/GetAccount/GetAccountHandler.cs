using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Identity;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Application.Accounts.GetAccount;

public sealed class GetAccountHandler(ICurrentUser currentUser, IAccountQueries queries)
    : IQueryHandler<GetAccountQuery, AccountDto>
{
    public async Task<Result<AccountDto>> Handle(GetAccountQuery query, CancellationToken cancellationToken)
    {
        var account = await queries.GetByIdForOwnerAsync(query.AccountId, currentUser.UserId, cancellationToken);

        // Someone else's account is reported as not found, so account ids cannot be probed.
        return account is null ? AccountErrors.NotFound : account;
    }
}
