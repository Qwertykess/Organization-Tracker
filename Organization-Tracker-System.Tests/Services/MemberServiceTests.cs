using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

public class MemberServiceTests
{
    private readonly TestDb testDb = new();

    private MemberService CreateService() => new(testDb.NewContext());

    [Fact]
    public void GetMembers_ListsOnlyAcceptedMembers_SortedByName()
    {
        var members = CreateService().GetMembers();

        // not the officer (U010), the developer (U020) or the guest (G001)
        Assert.Equal(["Angela Cruz", "Carlo Reyes", "Maria Santos"], members.Select(m => m.fullName));
    }

    [Fact]
    public void GetMembers_SkipsMembersWhoAreNotAcceptedYet()
    {
        using (var setup = testDb.NewContext())
        {
            setup.Users.Add(new UserModel { userID = "U004", fullName = "New Person", emailAddress = "new@email.com", accountRole = AccountRoles.Member });
            setup.UserAccount.Add(new UserAccountModel { userID = "U004", accountStatus = AccountStatus.Pending_Verification });
            setup.SaveChanges();
        }

        var members = CreateService().GetMembers();

        Assert.DoesNotContain(members, m => m.userID == "U004");
    }

    [Fact]
    public void GetMember_BuildsHistoryNewestEventFirst()
    {
        var maria = CreateService().GetMember("U001");

        Assert.NotNull(maria);
        Assert.Equal(["Campus Clean-up Drive", "Intro to Python Workshop"], maria.History.Select(h => h.eventName));
    }

    [Fact]
    public void GetMember_CalculatesJoinedAttendedAndRate()
    {
        var maria = CreateService().GetMember("U001")!;

        Assert.Equal(2, maria.Joined);      // E001 and E002
        Assert.Equal(1, maria.Attended);    // present at E001, E002 not recorded yet
        Assert.Equal(50.0, maria.Rate);
    }

    [Fact]
    public void GetMember_IncludesContributions()
    {
        var maria = CreateService().GetMember("U001")!;

        var workshop = maria.History.Single(h => h.eventName == "Intro to Python Workshop");
        Assert.Equal(["Registration desk", "Workshop facilitator"], workshop.contributions.Order());
        Assert.Equal(AttendanceStatus.Present, workshop.attendanceStatus);
    }

    [Fact]
    public void GetMember_LeavesOutContributionsNamedNone()
    {
        using (var setup = testDb.NewContext())
        {
            setup.Contribution.Add(new ContributionModel { userID = "U003", eventID = "E002", contribution = "None" });
            setup.SaveChanges();
        }

        var angela = CreateService().GetMember("U003")!;

        Assert.Empty(angela.History.Single(h => h.eventName == "Campus Clean-up Drive").contributions);
    }

    [Fact]
    public void GetMember_ReturnsNull_WhenUserDoesNotExist()
    {
        Assert.Null(CreateService().GetMember("U999"));
    }

    // ---------- GetHistory (the member's own History page) ----------

    [Fact]
    public void GetHistory_ListsJoinedEventsNewestFirst_WithJoinTypeAndAttendance()
    {
        var history = CreateService().GetHistory("U001");

        Assert.Equal(2, history.Count);

        var cleanup = history[0];   // Dec 12, newer
        Assert.Equal("Campus Clean-up Drive", cleanup.eventName);
        Assert.Equal(new DateOnly(2026, 12, 12), cleanup.eventDate);
        Assert.Equal(JoinType.Participant, cleanup.joinType);
        Assert.Equal(AttendanceStatus.Not_Yet_Recorded, cleanup.attendanceStatus);

        var workshop = history[1];  // Nov 14
        Assert.Equal("Intro to Python Workshop", workshop.eventName);
        Assert.Equal(JoinType.Volunteer, workshop.joinType);
        Assert.Equal(AttendanceStatus.Present, workshop.attendanceStatus);
    }

    [Fact]
    public void GetHistory_ShowsAbsent()
    {
        var angela = CreateService().GetHistory("U003");

        Assert.Equal(AttendanceStatus.Absent, angela.Single(h => h.eventName == "Intro to Python Workshop").attendanceStatus);
    }

    [Fact]
    public void GetHistory_OnlyIncludesThatUsersEvents()
    {
        var carlo = CreateService().GetHistory("U002");

        var row = Assert.Single(carlo);   // Carlo only joined E001
        Assert.Equal("Intro to Python Workshop", row.eventName);
    }

    [Fact]
    public void GetHistory_IsSameAsTheOfficersMemberPage()
    {
        var service = CreateService();

        Assert.Equal(
            service.GetMember("U001")!.History.Select(h => (h.eventName, h.joinType, h.attendanceStatus)),
            service.GetHistory("U001").Select(h => (h.eventName, h.joinType, h.attendanceStatus)));
    }

    [Theory]
    [InlineData("U010")]   // the officer has not joined anything
    [InlineData("U999")]   // unknown user
    [InlineData("")]       // no user id in the cookie
    public void GetHistory_IsEmpty_WhenNothingWasJoined(string userId)
    {
        Assert.Empty(CreateService().GetHistory(userId));
    }
}
