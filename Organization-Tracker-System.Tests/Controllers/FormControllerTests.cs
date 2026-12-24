using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Controllers;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Tests.Controllers;

// In a unit test there is no model binding, so the tests add the ModelState errors themselves.
[TestFixture]
public class FormControllerTests
{
    private TestDb testDb = null!;

    [SetUp]
    public void SetUp()
    {
        testDb = new TestDb();   // fresh sample data before every test
    }

    private static T WithHttpContext<T>(T controller) where T : Controller
    {
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        return controller;
    }

    private AccountController CreateAccountController() => WithHttpContext(
        new AccountController(new AccountService(testDb.NewContext(), new FakeEmailSender(), new PasswordHasher<UserModel>())));

    private EventsController CreateEventsController() => WithHttpContext(
        new EventsController(new EventRegistrationService(testDb.NewContext())));

    private OfficerController CreateOfficerController()
    {
        var db = testDb.NewContext();
        var events = new EventService(db);
        var attendance = new AttendanceService(db);
        return WithHttpContext(new OfficerController(events, attendance, new MemberService(db), new AccountApprovalService(db),
            new IdScanService(events, attendance, new FakeOcrReader(), new FakeIdImageStore())));
    }

    // errors shown in the summary at the top of the form
    private static string[] FormErrors(Controller controller) =>
        controller.ModelState[string.Empty]?.Errors.Select(e => e.ErrorMessage).ToArray() ?? [];

    // ---------- login ----------

    [Test]
    public async Task Login_WithInvalidModelState_ShowsTheFormAgain_WithoutLoggingIn()
    {
        // Arrange: correct details, but the form failed validation
        var controller = CreateAccountController();
        controller.ModelState.AddModelError("Email", "Please enter a valid email address.");
        var model = new LoginViewModel { Email = "maria.santos@email.com", Password = "Password123!" };

        // Act
        var result = await controller.Login(model);

        // Assert: the same form comes back, and the password was never checked
        var view = result as ViewResult;
        Assert.That(view, Is.Not.Null);
        Assert.That(view!.Model, Is.SameAs(model));
        Assert.That(FormErrors(controller), Is.Empty);
    }

    [Test]
    public async Task Login_WithWrongPassword_AddsTheMessageToModelState()
    {
        // Arrange
        var controller = CreateAccountController();
        var model = new LoginViewModel { Email = "maria.santos@email.com", Password = "WrongPassword!" };

        // Act
        var result = await controller.Login(model);

        // Assert
        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.ModelState.IsValid, Is.False);
        Assert.That(FormErrors(controller), Is.EqualTo(new[] { "Wrong email or password." }));
    }

    // ---------- register ----------

    [Test]
    public void Register_WithInvalidModelState_SavesNothing()
    {
        // Arrange
        var controller = CreateAccountController();
        controller.ModelState.AddModelError("ConfirmPassword", "Passwords do not match.");
        var model = new RegisterViewModel
        {
            FullName = "New Person", Email = "new.person@email.com", Password = "secret123", ConfirmPassword = "other1234"
        };

        // Act
        var result = controller.Register(model);

        // Assert
        Assert.That((result as ViewResult)?.Model, Is.SameAs(model));
        using var db = testDb.NewContext();
        Assert.That(db.Users.Any(u => u.emailAddress == "new.person@email.com"), Is.False);
    }

    [Test]
    public void Register_WithTakenEmail_ShowsTheFormAgain_WithTheMessage()
    {
        // Arrange: Maria already has a verified account
        var controller = CreateAccountController();
        var model = new RegisterViewModel
        {
            FullName = "Maria Again", Email = "maria.santos@email.com", Password = "secret123", ConfirmPassword = "secret123"
        };

        // Act
        var result = controller.Register(model);

        // Assert
        Assert.That((result as ViewResult)?.Model, Is.SameAs(model));
        Assert.That(FormErrors(controller), Is.EqualTo(new[] { "This email is already registered. Please log in." }));
    }

    [Test]
    public void Register_WithValidForm_GoesToVerifyOtp()
    {
        // Arrange
        var controller = CreateAccountController();
        var model = new RegisterViewModel
        {
            FullName = "New Person", Email = "new.person@email.com", Password = "secret123", ConfirmPassword = "secret123"
        };

        // Act
        var result = controller.Register(model);

        // Assert
        var redirect = result as RedirectToActionResult;
        Assert.That(redirect?.ActionName, Is.EqualTo("VerifyOtp"));
        Assert.That(redirect!.RouteValues!["email"], Is.EqualTo("new.person@email.com"));
    }

    // ---------- verify OTP ----------

    [Test]
    public void VerifyOtp_WithInvalidModelState_ShowsTheFormAgain_WithTheEmail()
    {
        // Arrange
        var controller = CreateAccountController();
        controller.ModelState.AddModelError("Otp", "The code must be 6 digits.");
        var model = new VerifyOtpViewModel { Email = "  new.person@email.com ", Otp = "12" };

        // Act
        var result = controller.VerifyOtp(model);

        // Assert
        var shown = (result as ViewResult)?.Model as VerifyOtpViewModel;
        Assert.That(shown, Is.Not.Null);
        Assert.That(shown!.Email, Is.EqualTo("new.person@email.com"));   // trimmed
    }

    // ---------- guest join ----------

    [Test]
    public async Task GuestJoin_WithInvalidModelState_CreatesNoGuest()
    {
        // Arrange
        var controller = CreateEventsController();
        controller.ModelState.AddModelError("Email", "Please enter a valid email address.");
        var model = new GuestJoinViewModel { EventID = "E002", FullName = "Juan Dela Cruz", Email = "juan" };

        // Act
        var result = await controller.GuestJoin(model);

        // Assert
        var shown = (result as ViewResult)?.Model as GuestJoinViewModel;
        Assert.That(shown?.EventName, Is.EqualTo("Campus Clean-up Drive"));
        using var db = testDb.NewContext();
        Assert.That(db.Users.Any(u => u.fullName == "Juan Dela Cruz"), Is.False);
    }

    [Test]
    public async Task GuestJoin_WithMemberEmail_ShowsTheFormAgain_WithTheMessage()
    {
        // Arrange
        var controller = CreateEventsController();
        var model = new GuestJoinViewModel { EventID = "E002", FullName = "Someone", Email = "maria.santos@email.com" };

        // Act
        var result = await controller.GuestJoin(model);

        // Assert
        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(FormErrors(controller), Is.EqualTo(new[] { "This email belongs to a registered account. Please log in instead." }));
    }

    [Test]
    public async Task GuestJoin_ReturnsNotFound_ForUnknownEvent()
    {
        // Arrange
        var controller = CreateEventsController();
        var model = new GuestJoinViewModel { EventID = "E999", FullName = "Juan", Email = "juan@email.com" };

        // Act
        var result = await controller.GuestJoin(model);

        // Assert
        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    // ---------- event form ----------

    [Test]
    public void EventForm_WithInvalidModelState_KeepsWhatWasTyped_AndSavesNothing()
    {
        // Arrange
        var controller = CreateOfficerController();
        controller.ModelState.AddModelError("endTime", "The end time must be after the start time.");
        var model = new EventItem
        {
            eventID = "E001", eventName = "Renamed Workshop",
            startTime = new TimeOnly(12, 0), endTime = new TimeOnly(9, 0)
        };

        // Act
        var result = controller.EventForm(model);

        // Assert
        Assert.That((result as ViewResult)?.Model, Is.SameAs(model));
        using var db = testDb.NewContext();
        Assert.That(db.Events.Find("E001")!.eventName, Is.EqualTo("Intro to Python Workshop"));
    }

    [Test]
    public void EventForm_ReturnsNotFound_WhenEditingUnknownEvent()
    {
        // Arrange
        var controller = CreateOfficerController();
        var model = new EventItem { eventID = "E999", eventName = "Ghost Event" };

        // Act
        var result = controller.EventForm(model);

        // Assert
        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }
}
