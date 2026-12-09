using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Qhatu.Api.Common.DomainEvents;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;

namespace Qhatu.Tests.Unit;

public sealed class ValueObjectsTests
{
    [Fact]
    public void Money_ShouldRoundToTwoDecimalsAndRejectNegative()
    {
        var money = new Money(12.345m);
        money.Amount.Should().Be(12.35m);

        var act = () => new Money(-0.01m);
        act.Should().Throw<ValidationDomainException>()
           .Which.ErrorCode.Should().Be("INVALID_MONEY_AMOUNT");
    }

    [Fact]
    public void InstitutionalEmail_ShouldNormalizeAndExtractDomain()
    {
        var email = new InstitutionalEmail("  U20201234@UTP.EDU.PE ");
        email.Value.Should().Be("u20201234@utp.edu.pe");
        email.Domain.Should().Be("utp.edu.pe");
        email.MatchesAllowedDomains(["utp.edu.pe"]).Should().BeTrue();
        email.MatchesAllowedDomains(["pucp.edu.pe"]).Should().BeFalse();
    }

    [Fact]
    public void StudentCode_ShouldNormalizeToUpperInvariant()
    {
        var code = new StudentCode(" u20201234 ");
        code.Value.Should().Be("U20201234");
    }

    [Fact]
    public void TimeSlot_ShouldRejectEndBeforeOrEqualToStart()
    {
        var valid = new TimeSlot(new TimeOnly(12, 0), new TimeOnly(13, 0));
        valid.Contains(new TimeOnly(12, 15), new TimeOnly(12, 45)).Should().BeTrue();

        var act = () => new TimeSlot(new TimeOnly(13, 0), new TimeOnly(12, 0));
        act.Should().Throw<ValidationDomainException>()
           .Which.ErrorCode.Should().Be("INVALID_TIME_SLOT");
    }

    [Fact]
    public void R2ObjectKey_ShouldValidatePrefixAndRejectTraversal()
    {
        var univId = Guid.CreateVersion7();
        var prodId = Guid.CreateVersion7();
        var key = new R2ObjectKey($"products/{univId}/{prodId}/foto.webp");

        key.BelongsToProduct(univId, prodId).Should().BeTrue();
        key.BelongsToProduct(Guid.CreateVersion7(), prodId).Should().BeFalse();

        var act = () => new R2ObjectKey("products/../secret.txt");
        act.Should().Throw<ValidationDomainException>()
           .Which.ErrorCode.Should().Be("INVALID_R2_KEY");
    }

    [Fact]
    public async Task PostCommitDispatcher_ShouldIsolateHandlerFailures()
    {
        var services = new ServiceCollection();
        var secondExecuted = false;

        services.AddSingleton<IPostCommitEventHandler<DummyEvent>>(new FailingDummyHandler());
        services.AddSingleton<IPostCommitEventHandler<DummyEvent>>(new RecordingDummyHandler(() => secondExecuted = true));

        await using var sp = services.BuildServiceProvider();
        var dispatcher = new PostCommitDispatcher(sp, NullLogger<PostCommitDispatcher>.Instance);

        await dispatcher.DispatchAsync(new DummyEvent(), CancellationToken.None);

        secondExecuted.Should().BeTrue();
    }

    private sealed record DummyEvent : IPostCommitEvent;

    private sealed class FailingDummyHandler : IPostCommitEventHandler<DummyEvent>
    {
        public Task HandleAsync(DummyEvent postCommitEvent, CancellationToken ct) =>
            throw new InvalidOperationException("Simulated Redis outage");
    }

    private sealed class RecordingDummyHandler(Action onHandle) : IPostCommitEventHandler<DummyEvent>
    {
        public Task HandleAsync(DummyEvent postCommitEvent, CancellationToken ct)
        {
            onHandle();
            return Task.CompletedTask;
        }
    }
}
