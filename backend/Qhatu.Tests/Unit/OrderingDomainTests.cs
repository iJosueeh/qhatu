using FluentAssertions;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Domain.Entities.Ordering;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;

namespace Qhatu.Tests.Unit;

public sealed class OrderingDomainTests
{
    [Fact]
    public void StudentProfile_ApplyNoShowPenalty_ShouldSuspendOnSecondMiss()
    {
        var profile = new StudentProfile
        {
            UserId = Guid.CreateVersion7(),
            UniversityId = Guid.CreateVersion7(),
            StudentCode = new StudentCode("U20201111"),
            FullName = "Test Student",
            Career = "Sistemas",
            DefaultCampusId = Guid.CreateVersion7()
        };

        var now = DateTimeOffset.UtcNow;
        profile.ApplyNoShowPenalty(now);
        profile.MissedAppointments.Should().Be(1);
        profile.ReputationScore.Should().Be(4.50m);
        profile.BlockedUntil.Should().BeNull();

        profile.ApplyNoShowPenalty(now);
        profile.MissedAppointments.Should().Be(2);
        profile.ReputationScore.Should().Be(4.00m);
        profile.BlockedUntil.Should().BeAfter(now.AddDays(6));
    }

    [Fact]
    public void Appointment_StateTransitions_ShouldEnforceInvariants()
    {
        var now = DateTimeOffset.UtcNow;
        var appt = new Appointment
        {
            OrderId = Guid.CreateVersion7(),
            UniversityId = Guid.CreateVersion7(),
            SellerId = Guid.CreateVersion7(),
            CampusId = Guid.CreateVersion7(),
            MeetingPointId = Guid.CreateVersion7(),
            StartsAt = now.AddHours(1),
            EndsAt = now.AddHours(2),
            OtpHash = "hash",
            OtpCiphertext = "cipher",
            OtpExpiresAt = now.AddHours(3),
            Status = AppointmentStatus.Pending
        };

        appt.Confirm();
        appt.Status.Should().Be(AppointmentStatus.Confirmed);

        // Wrong OTP increments attempts
        appt.TryCompleteWithOtp(otpValid: false, now).Should().BeFalse();
        appt.FailedAttempts.Should().Be(1);

        // Valid OTP completes appointment
        appt.TryCompleteWithOtp(otpValid: true, now).Should().BeTrue();
        appt.Status.Should().Be(AppointmentStatus.Completed);

        // Cannot report NoShow after Completed
        var act = () => appt.MarkNoShow(now.AddHours(4));
        act.Should().Throw<ConflictException>();
    }
}
