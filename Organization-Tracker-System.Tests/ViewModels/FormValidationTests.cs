using System.ComponentModel.DataAnnotations;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Tests.ViewModels;

[TestFixture]
public class FormValidationTests
{
    // returns the names of the fields that failed validation
    private static List<string> InvalidFields(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).ToList();
    }

    private static string Text(int length) => new('a', length);

    // ---------- login ----------

    [Test]
    public void Login_IsValid_WithEmailAndPassword()
    {
        // Arrange
        var model = new LoginViewModel { Email = "maria.santos@email.com", Password = "Password123!" };

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.Empty);
    }

    [TestCase(null, "Password123!", "Email")]
    [TestCase("", "Password123!", "Email")]
    [TestCase("not-an-email", "Password123!", "Email")]
    [TestCase("maria.santos@email.com", null, "Password")]
    [TestCase("maria.santos@email.com", "", "Password")]
    public void Login_IsInvalid_WhenAFieldIsMissingOrWrong(string? email, string? password, string field)
    {
        // Arrange
        var model = new LoginViewModel { Email = email, Password = password };

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { field }));
    }

    // ---------- register ----------

    private static RegisterViewModel ValidRegistration() => new()
    {
        FullName = "New Person",
        Email = "new.person@email.com",
        Password = "secret123",
        ConfirmPassword = "secret123"
    };

    [Test]
    public void Register_IsValid_WithAllFields()
    {
        // Arrange
        var model = ValidRegistration();

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.Empty);
    }

    [Test]
    public void Register_IsValid_WithExactly8CharacterPassword_And100CharacterName()
    {
        // Arrange: the edges of the limits are still allowed
        var model = ValidRegistration();
        model.FullName = Text(100);
        model.Password = model.ConfirmPassword = "12345678";

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.Empty);
    }

    [Test]
    public void Register_IsInvalid_WhenPasswordIsShorterThan8()
    {
        // Arrange
        var model = ValidRegistration();
        model.Password = model.ConfirmPassword = "1234567";

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { "Password" }));
    }

    [Test]
    public void Register_IsInvalid_WhenPasswordsDoNotMatch()
    {
        // Arrange
        var model = ValidRegistration();
        model.ConfirmPassword = "different1";

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { "ConfirmPassword" }));
    }

    [Test]
    public void Register_IsInvalid_WhenNameIsLongerThan100()
    {
        // Arrange
        var model = ValidRegistration();
        model.FullName = Text(101);

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { "FullName" }));
    }

    [Test]
    public void Register_IsInvalid_WhenEverythingIsEmpty()
    {
        // Arrange
        var model = new RegisterViewModel();

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EquivalentTo(new[] { "FullName", "Email", "Password", "ConfirmPassword" }));
    }

    // ---------- verify OTP ----------

    [TestCase("123456", true)]
    [TestCase("000000", true)]
    [TestCase("12345", false)]     // too short
    [TestCase("1234567", false)]   // too long
    [TestCase("12a456", false)]    // not only digits
    [TestCase("", false)]
    [TestCase(null, false)]
    public void VerifyOtp_AcceptsOnlySixDigits(string? otp, bool expectedValid)
    {
        // Arrange
        var model = new VerifyOtpViewModel { Email = "new.person@email.com", Otp = otp };

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid.Count == 0, Is.EqualTo(expectedValid));
    }

    // ---------- guest join ----------

    [TestCase("Juan Dela Cruz", "juan@email.com", null)]
    [TestCase("", "juan@email.com", "FullName")]
    [TestCase("Juan Dela Cruz", "juan", "Email")]
    [TestCase("Juan Dela Cruz", "", "Email")]
    public void GuestJoin_ChecksNameAndEmail(string fullName, string email, string? invalidField)
    {
        // Arrange
        var model = new GuestJoinViewModel { EventID = "E002", FullName = fullName, Email = email };

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(invalidField == null ? Array.Empty<string>() : new[] { invalidField }));
    }

    // ---------- event form ----------

    private static EventItem ValidEvent() => new()
    {
        eventName = "Coding Bootcamp",
        startTime = new TimeOnly(9, 0),
        endTime = new TimeOnly(12, 0),
        participantSlots = 20,
        volunteerSlots = 3
    };

    [Test]
    public void Event_IsValid_WithoutDescriptionOrHosts()
    {
        // Arrange
        var model = ValidEvent();
        model.eventDescription = null;
        model.HostsCsv = null;

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.Empty);
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Event_IsInvalid_WithoutAName(string name)
    {
        // Arrange
        var model = ValidEvent();
        model.eventName = name;

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { "eventName" }));
    }

    [Test]
    public void Event_IsInvalid_WhenNameIsLongerThan100()
    {
        // Arrange
        var model = ValidEvent();
        model.eventName = Text(101);

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { "eventName" }));
    }

    [TestCase(12, 9)]    // ends before it starts
    [TestCase(9, 9)]     // ends when it starts
    public void Event_IsInvalid_WhenEndTimeIsNotAfterStartTime(int start, int end)
    {
        // Arrange
        var model = ValidEvent();
        model.startTime = new TimeOnly(start, 0);
        model.endTime = new TimeOnly(end, 0);

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { "endTime" }));
    }

    [TestCase(-1, 3, "participantSlots")]
    [TestCase(1024, 3, "participantSlots")]
    [TestCase(20, -1, "volunteerSlots")]
    [TestCase(20, 1024, "volunteerSlots")]
    public void Event_IsInvalid_WhenSlotsAreOutOfRange(int participants, int volunteers, string field)
    {
        // Arrange
        var model = ValidEvent();
        model.participantSlots = participants;
        model.volunteerSlots = volunteers;

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.EqualTo(new[] { field }));
    }

    [TestCase(0, 0)]
    [TestCase(1023, 1023)]
    public void Event_IsValid_AtTheEdgesOfTheSlotRange(int participants, int volunteers)
    {
        // Arrange
        var model = ValidEvent();
        model.participantSlots = participants;
        model.volunteerSlots = volunteers;

        // Act
        var invalid = InvalidFields(model);

        // Assert
        Assert.That(invalid, Is.Empty);
    }
}
