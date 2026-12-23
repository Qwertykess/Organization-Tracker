using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

[TestFixture]
public class MemberServiceTests
{
    private TestDb testDb = null!;

    [SetUp]
    public void SetUp()
    {
        testDb = new TestDb();   // fresh sample data before every test
    }

    private MemberService CreateService() => new(testDb.NewContext());

    [Test]
    public void GetMembers_ListsOnlyAcceptedMembers_SortedByName()
    {
        // Arrange
        var service = CreateService();

        // Act
        var members = service.GetMembers();

        // Assert: not the officer (U010), the developer (U020) or the guest (G001)
        Assert.That(members.Select(m => m.fullName), Is.EqualTo(new[] { "Angela Cruz", "Carlo Reyes", "Maria Santos" }));
    }

    [Test]
    public void GetMembers_SkipsMembersWhoAreNotAcceptedYet()
    {
        // Arrange
        using (var setup = testDb.NewContext())
        {
            setup.Users.Add(new UserModel { userID = "U004", fullName = "New Person", emailAddress = "new@email.com", accountRole = AccountRoles.Member });
            setup.UserAccount.Add(new UserAccountModel { userID = "U004", accountStatus = AccountStatus.Pending_Verification });
            setup.SaveChanges();
        }

        // Act
        var members = CreateService().GetMembers();

        // Assert
        Assert.That(members.Select(m => m.userID), Does.Not.Contain("U004"));
    }

    [Test]
    public void GetMember_BuildsHistoryNewestEventFirst()
    {
        // Arrange
        var service = CreateService();

        // Act
        var maria = service.GetMember("U001");

        // Assert
        Assert.That(maria, Is.Not.Null);
        Assert.That(maria!.History.Select(h => h.eventName), Is.EqualTo(new[] { "Campus Clean-up Drive", "Intro to Python Workshop" }));
    }

    [Test]
    public void GetMember_CalculatesJoinedAttendedAndRate()
    {
        // Arrange
        var service = CreateService();

        // Act
        var maria = service.GetMember("U001")!;

        // Assert
        Assert.That(maria.Joined, Is.EqualTo(2));      // E001 and E002
        Assert.That(maria.Attended, Is.EqualTo(1));    // present at E001, E002 not recorded yet
        Assert.That(maria.Rate, Is.EqualTo(50.0));
    }

    [Test]
    public void GetMember_IncludesContributions()
    {
        // Arrange
        var service = CreateService();

        // Act
        var maria = service.GetMember("U001")!;

        // Assert
        var workshop = maria.History.Single(h => h.eventName == "Intro to Python Workshop");
        Assert.That(workshop.contributions.Order(), Is.EqualTo(new[] { "Registration desk", "Workshop facilitator" }));
        Assert.That(workshop.attendanceStatus, Is.EqualTo(AttendanceStatus.Present));
    }

    [Test]
    public void GetMember_LeavesOutContributionsNamedNone()
    {
        // Arrange
        using (var setup = testDb.NewContext())
        {
            setup.Contribution.Add(new ContributionModel { userID = "U003", eventID = "E002", contribution = "None" });
            setup.SaveChanges();
        }

        // Act
        var angela = CreateService().GetMember("U003")!;

        // Assert
        Assert.That(angela.History.Single(h => h.eventName == "Campus Clean-up Drive").contributions, Is.Empty);
    }

    [Test]
    public void GetMember_ReturnsNull_WhenUserDoesNotExist()
    {
        // Arrange
        var service = CreateService();

        // Act
        var member = service.GetMember("U999");

        // Assert
        Assert.That(member, Is.Null);
    }

    // ---------- GetHistory (the member's own History page) ----------

    [Test]
    public void GetHistory_ListsJoinedEventsNewestFirst_WithJoinTypeAndAttendance()
    {
        // Arrange
        var service = CreateService();

        // Act
        var history = service.GetHistory("U001");

        // Assert
        Assert.That(history, Has.Count.EqualTo(2));

        var cleanup = history[0];   // Dec 12, newer
        Assert.That(cleanup.eventName, Is.EqualTo("Campus Clean-up Drive"));
        Assert.That(cleanup.eventDate, Is.EqualTo(new DateOnly(2026, 12, 12)));
        Assert.That(cleanup.joinType, Is.EqualTo(JoinType.Participant));
        Assert.That(cleanup.attendanceStatus, Is.EqualTo(AttendanceStatus.Not_Yet_Recorded));

        var workshop = history[1];  // Nov 14
        Assert.That(workshop.eventName, Is.EqualTo("Intro to Python Workshop"));
        Assert.That(workshop.joinType, Is.EqualTo(JoinType.Volunteer));
        Assert.That(workshop.attendanceStatus, Is.EqualTo(AttendanceStatus.Present));
    }

    [Test]
    public void GetHistory_ShowsAbsent()
    {
        // Arrange: Angela (U003) was absent from E001
        var service = CreateService();

        // Act
        var angela = service.GetHistory("U003");

        // Assert
        Assert.That(angela.Single(h => h.eventName == "Intro to Python Workshop").attendanceStatus, Is.EqualTo(AttendanceStatus.Absent));
    }

    [Test]
    public void GetHistory_OnlyIncludesThatUsersEvents()
    {
        // Arrange: Carlo (U002) only joined E001
        var service = CreateService();

        // Act
        var carlo = service.GetHistory("U002");

        // Assert
        Assert.That(carlo.Select(h => h.eventName), Is.EqualTo(new[] { "Intro to Python Workshop" }));
    }

    [Test]
    public void GetHistory_IsSameAsTheOfficersMemberPage()
    {
        // Arrange
        var service = CreateService();

        // Act
        var fromOfficerPage = service.GetMember("U001")!.History.Select(h => (h.eventName, h.joinType, h.attendanceStatus));
        var fromHistoryPage = service.GetHistory("U001").Select(h => (h.eventName, h.joinType, h.attendanceStatus));

        // Assert
        Assert.That(fromHistoryPage, Is.EqualTo(fromOfficerPage));
    }

    [TestCase("U010")]   // the officer has not joined anything
    [TestCase("U999")]   // unknown user
    [TestCase("")]       // no user id in the cookie
    public void GetHistory_IsEmpty_WhenNothingWasJoined(string userId)
    {
        // Arrange
        var service = CreateService();

        // Act
        var history = service.GetHistory(userId);

        // Assert
        Assert.That(history, Is.Empty);
    }
}
