using Shouldly;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;
using Xunit;

namespace WorkPermit.Domain.Tests;

public sealed class PermitRequestTests
{
    [Fact]
    public void CreateAndWorkflowTransitions_RecordAuditLogsAndRotateConcurrencyStamp()
    {
        var now = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var deptId = Guid.CreateVersion7();
        var requestorId = Guid.CreateVersion7();
        var approverId = Guid.CreateVersion7();

        var permit = HotWorkPermit.Create(
            "PTW-HW-20261223-0001",
            "Welding on flare header",
            "TIG welding on support bracket",
            "Unit 200",
            deptId,
            requestorId,
            AtexZone.Zone2,
            now.AddHours(1),
            now.AddHours(9),
            "TIG Welder",
            0m,
            Guid.CreateVersion7(),
            15m,
            "requestor@workpermit.local",
            now);

        permit.Status.ShouldBe(PermitStatus.Draft);
        permit.AuditLogs.Count.ShouldBe(1);
        var initialStamp = permit.ConcurrencyStamp;

        var submitResult = permit.Submit(requestorId, "requestor@workpermit.local", now.AddMinutes(5));
        submitResult.IsSuccess.ShouldBeTrue();
        permit.Status.ShouldBe(PermitStatus.Submitted);
        permit.ConcurrencyStamp.ShouldNotBe(initialStamp);

        var stampAfterSubmit = permit.ConcurrencyStamp;
        var approveResult = permit.Approve(approverId, "admin@workpermit.local", now.AddMinutes(10), "Verified");
        approveResult.IsSuccess.ShouldBeTrue();
        permit.Status.ShouldBe(PermitStatus.Approved);
        permit.ConcurrencyStamp.ShouldNotBe(stampAfterSubmit);
        permit.AuditLogs.Count.ShouldBe(3);

        var closeResult = permit.Close(approverId, "admin@workpermit.local", now.AddHours(10));
        closeResult.IsSuccess.ShouldBeTrue();
        permit.Status.ShouldBe(PermitStatus.Closed);
        permit.AuditLogs.Count.ShouldBe(4);
    }

    [Fact]
    public void Reject_WithoutReason_ReturnsValidationFailure()
    {
        var now = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var permit = ColdWorkPermit.Create(
            "PTW-CW-20261223-0001",
            "Valve packing replacement",
            "Replace gland packing",
            "Unit 100",
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            AtexZone.None,
            now.AddHours(1),
            now.AddHours(5),
            "Mechanical",
            false,
            "Non-sparking wrenches",
            "requestor@workpermit.local",
            now);

        permit.Submit(permit.RequestorId, "requestor@workpermit.local", now.AddMinutes(1)).IsSuccess.ShouldBeTrue();

        var rejectResult = permit.Reject(Guid.CreateVersion7(), "admin@workpermit.local", now.AddMinutes(2), "   ");
        rejectResult.IsFailure.ShouldBeTrue();
        rejectResult.Error.Code.ShouldBe(ErrorCode.Validation);
        permit.Status.ShouldBe(PermitStatus.Submitted);
    }
}
