using Wallet.Payments.Application.Transfers;
using Wallet.Payments.Application.Transfers.GetTransfer;
using Wallet.Payments.Domain.Transfers;

namespace Wallet.Payments.UnitTests.Application;

public class GetTransferHandlerTests
{
    private static readonly TransferDto AliceTransfer = new(
        Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 25m, "EUR", "Pending", null, null, null, null,
        new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero));

    private readonly FakeTransferQueries _queries = new();

    public GetTransferHandlerTests() => _queries.Rows.Add(("alice", AliceTransfer));

    [Fact]
    public async Task Handle_OwnTransfer_ReturnsIt()
    {
        var result = await CreateHandler("alice").Handle(new GetTransferQuery(AliceTransfer.Id), TestContext.Current.CancellationToken);

        Assert.Equal(AliceTransfer, result.Value);
    }

    [Fact]
    public async Task Handle_SomeoneElsesTransfer_IsNotFound()
    {
        var result = await CreateHandler("bob").Handle(new GetTransferQuery(AliceTransfer.Id), TestContext.Current.CancellationToken);

        Assert.Equal(TransferErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Handle_UnknownTransfer_IsNotFound()
    {
        var result = await CreateHandler("alice").Handle(new GetTransferQuery(Guid.CreateVersion7()), TestContext.Current.CancellationToken);

        Assert.Equal(TransferErrors.NotFound, result.Error);
    }

    private GetTransferHandler CreateHandler(string userId) => new(new FakeCurrentUser(userId), _queries);
}
