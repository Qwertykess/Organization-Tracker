using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

// For OCR Checking
using Sdcb.SimdCodecs;
using Sdcb.SimdCodecs.Abstractions;
using Sdcb.SimdPaddleOCR;
using Sdcb.SimdPaddleOCR.Models.ChineseV6Small;

namespace Organization_Tracker_System.Controllers;

[Authorize(Roles = "Officer,Developer")]
public class OfficerController(SystemDbContext db) : Controller
{
    public IActionResult Events()
    {
        var list = new List<EventItem>();

        var events = db.Events.OrderBy(e => e.eventDate).ToList();
        foreach (var e in events)
        {
            list.Add(ToItem(e));
        }

        return View(list);
    }

    public IActionResult EventForm(string? id)
    {
        if (id == null) return View(new EventItem());

        var e = db.Events.Find(id);
        if (e == null) return NotFound();

        return View(ToItem(e));
    }

    [HttpPost]
    public IActionResult EventForm(EventItem model)
    {
        // simple checks; if something is wrong we go back to a blank form
        if (string.IsNullOrWhiteSpace(model.eventName) || model.endTime <= model.startTime || model.participantSlots < 0 || model.volunteerSlots < 0)
        {
            TempData["Msg"] = "Event not saved: check the name, the times and the slots.";
            return RedirectToAction(nameof(EventForm),
                new { id = string.IsNullOrEmpty(model.eventID) ? null : model.eventID });
        }

        EventModel ev;

        if (string.IsNullOrEmpty(model.eventID))
        {
            // ADD
            ev = new EventModel();
            ev.eventID = NextEventId();
            ev.createdBy = User.Identity?.Name ?? "";
            db.Events.Add(ev);
        }
        else
        {
            // EDIT
            ev = db.Events.Find(model.eventID);
            if (ev == null) return NotFound();
        }

        ev.eventName = model.eventName.Trim();
        ev.eventDescription = model.eventDescription ?? "";
        ev.eventStatus = model.eventStatus;
        ev.eventDate = model.eventDate;
        ev.startTime = model.startTime;
        ev.endTime = model.endTime;
        ev.participantSlots = model.participantSlots;
        ev.volunteerSlots = model.volunteerSlots;

        // hosts: remove the old ones, save, then add the new list
        var oldHosts = db.HostedEvents.Where(h => h.eventID == ev.eventID).ToList();
        db.HostedEvents.RemoveRange(oldHosts);
        db.SaveChanges();

        foreach (var name in model.hosts.Distinct())
        {
            db.HostedEvents.Add(new EventHostModel { eventID = ev.eventID, hostName = name });
        }
        db.SaveChanges();

        TempData["Msg"] = "Event saved.";
        return RedirectToAction(nameof(Events));
    }

    [HttpPost]
    public IActionResult DeleteEvent(string id)
    {
        var ev = db.Events.Find(id);
        if (ev == null) return NotFound();

        db.Events.Remove(ev);
        db.SaveChanges();

        TempData["Msg"] = "Event deleted.";
        return RedirectToAction(nameof(Events));
    }

    public IActionResult Attendance()
    {
        var list = new List<EventItem>();

        var events = db.Events.OrderByDescending(e => e.eventDate).ToList();
        foreach (var e in events)
        {
            list.Add(ToItem(e));
        }

        // people recorded through an ID scan, newest first
        var scanned = new List<ScanRowModel>();

        var rows = db.Attendance
            .Where(a => a.imageFileID != null)
            .OrderByDescending(a => a.dateRecorded)
            .Take(20)
            .ToList();

        foreach (var a in rows)
        {
            var user = db.Users.Find(a.userID);
            var ev = db.Events.Find(a.eventID);
            var upload = db.IDUploads.Find(a.imageFileID!);
            if (user == null || ev == null) continue;

            scanned.Add(new ScanRowModel
            {
                eventName = ev.eventName,
                fullName = user.fullName,
                detectedText = upload?.detectedNameByOCR ?? "",
                status = a.attendanceStatus
            });
        }

        ViewBag.Scanned = scanned;
        return View(list);
    }

    public IActionResult AttendanceRecord(string id)
    {
        var ev = db.Events.Find(id);
        if (ev == null) return NotFound();

        var rows = new List<AttendanceRowModel>();

        var registrations = db.Registration.Where(r => r.eventID == id).ToList();
        foreach (var reg in registrations)
        {
            var user = db.Users.Find(reg.userID);
            if (user == null) continue;

            var row = new AttendanceRowModel
            {
                userID = user.userID,
                fullName = user.fullName,
                joinType = reg.joinType
            };

            var attendance = db.Attendance.Find(reg.userID, reg.eventID);
            if (attendance != null)
            {
                row.status = attendance.attendanceStatus;
                row.notes = attendance.officerNotes;
            }

            var contributions = db.Contribution
                .Where(c => c.userID == reg.userID && c.eventID == reg.eventID)
                .ToList();
            foreach (var c in contributions)
            {
                row.contributions.Add(c.contribution);
            }

            rows.Add(row);
        }

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;
        ViewBag.EventDate = ev.eventDate.ToString("MMM dd, yyyy");

        return View(rows.OrderBy(r => r.fullName).ToList());
    }

    [HttpPost]
    public IActionResult RecordAttendance(string eventId, string userId, AttendanceStatus status, string? notes)
    {
        var reg = db.Registration.Find(userId, eventId);
        if (reg == null) return NotFound();

        var attendance = GetOrCreateAttendance(userId, eventId);

        attendance.attendanceStatus = status;
        attendance.officerNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        attendance.recordedBy = User.Identity?.Name;
        attendance.dateRecorded = DateOnly.FromDateTime(DateTime.Today);

        db.SaveChanges();

        TempData["Msg"] = "Attendance saved.";
        return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
    }

    [HttpPost]
    public IActionResult AddContribution(string eventId, string userId, string contribution)
    {
        var reg = db.Registration.Find(userId, eventId);
        if (reg == null) return NotFound();

        if (reg.joinType != JoinType.Volunteer)
        {
            TempData["Msg"] = "Only volunteers can have contributions.";
            return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
        }

        contribution = (contribution ?? "").Trim();
        if (contribution == "" || contribution == "None" || contribution.Length > 150)
        {
            TempData["Msg"] = "Contribution not saved: write something up to 150 characters.";
            return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
        }

        var alreadyThere = db.Contribution.Any(c => c.userID == userId && c.eventID == eventId && c.contribution == contribution);
        if (alreadyThere)
        {
            TempData["Msg"] = "That contribution is already listed.";
            return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
        }

        // a contribution needs an attendance row, so make one if it is missing
        GetOrCreateAttendance(userId, eventId);

        db.Contribution.Add(new ContributionModel { userID = userId, eventID = eventId, contribution = contribution });
        db.SaveChanges();

        TempData["Msg"] = "Contribution added.";
        return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
    }

    [HttpPost]
    public IActionResult RemoveContribution(string eventId, string userId, string contribution)
    {
        var c = db.Contribution.Find(userId, eventId, contribution);
        if (c != null)
        {
            db.Contribution.Remove(c);
            db.SaveChanges();
            TempData["Msg"] = "Contribution removed.";
        }

        return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
    }

    // finds the attendance row, or adds a new one (private, so it is not a page)
    private AttendanceModel GetOrCreateAttendance(string userId, string eventId)
    {
        var attendance = db.Attendance.Find(userId, eventId);
        if (attendance == null)
        {
            attendance = new AttendanceModel { userID = userId, eventID = eventId };
            db.Attendance.Add(attendance);
        }
        return attendance;
    }

    public IActionResult Members()
    {
        var memberList = new List<MemberRow>();

        // only accepted accounts whose role is Member
        var accounts = db.UserAccount
            .Where(a => a.accountStatus == AccountStatus.Accepted)
            .ToList();

        foreach (var account in accounts)
        {
            var user = db.Users.Find(account.userID);
            if (user == null) continue;
            if (user.accountRole != AccountRoles.Member) continue;

            memberList.Add(new MemberRow
            {
                userID = user.userID,
                fullName = user.fullName,
                emailAddress = user.emailAddress,
                History = BuildHistory(user.userID)
            });
        }

        return View(memberList.OrderBy(m => m.fullName).ToList());
    }

    public IActionResult MemberDetails(string id)
    {
        var user = db.Users.Find(id);
        if (user == null) return NotFound();

        var member = new MemberRow
        {
            userID = user.userID,
            fullName = user.fullName,
            emailAddress = user.emailAddress,
            History = BuildHistory(user.userID)
        };

        return View(member);
    }

    public IActionResult Pending()
    {
        var pendingList = new List<AccountRow>();

        // accounts that verified their email but are not accepted yet
        var accounts = db.UserAccount
            .Where(a => a.accountStatus == AccountStatus.Pending_Verification)
            .ToList();

        foreach (var account in accounts)
        {
            var user = db.Users.Find(account.userID);
            if (user == null) continue;

            pendingList.Add(new AccountRow
            {
                userID = user.userID,
                fullName = user.fullName,
                emailAddress = user.emailAddress,
                accountRole = user.accountRole,
                accountStatus = account.accountStatus
            });
        }

        return View(pendingList);
    }

    [HttpPost]
    public IActionResult Accept(string id)
    {
        var account = db.UserAccount.Find(id);
        if (account == null) return NotFound();

        account.accountStatus = AccountStatus.Accepted;
        account.dateAccepted = DateOnly.FromDateTime(DateTime.Today);
        account.acceptedBy = User.Identity?.Name;

        db.SaveChanges();

        TempData["Msg"] = "Account accepted.";
        return RedirectToAction(nameof(Pending));
    }

    public IActionResult Roles()
    {
        var accountList = new List<AccountRow>();

        var accounts = db.UserAccount
            .Where(a => a.accountStatus == AccountStatus.Accepted)
            .ToList();

        foreach (var account in accounts)
        {
            var user = db.Users.Find(account.userID);
            if (user == null) continue;

            accountList.Add(new AccountRow
            {
                userID = user.userID,
                fullName = user.fullName,
                emailAddress = user.emailAddress,
                accountRole = user.accountRole,
                accountStatus = account.accountStatus
            });
        }

        ViewBag.IsDev = false;
        ViewBag.CurrentUserId = User.Identity?.Name;
        return View("~/Views/Shared/Roles.cshtml", accountList);
    }

    [HttpPost]
    public IActionResult ChangeRole(string id, AccountRoles role)
    {
        var user = db.Users.Find(id);
        if (user == null) return NotFound();

        // officers only handle members; officers and developers are changed on the developer page
        if (user.accountRole != AccountRoles.Member || role != AccountRoles.Member)
        {
            return Forbid();
        }

        user.accountRole = role;
        db.SaveChanges();

        TempData["Msg"] = $"Role changed to {role}.";
        return RedirectToAction(nameof(Roles));
    }

    private EventItem ToItem(EventModel e)
    {
        var item = new EventItem
        {
            eventID = e.eventID,
            eventName = e.eventName,
            eventDescription = e.eventDescription,
            eventStatus = e.eventStatus,
            eventDate = e.eventDate,
            startTime = e.startTime,
            endTime = e.endTime,
            participantSlots = e.participantSlots,
            volunteerSlots = e.volunteerSlots
        };

        item.hosts = db.HostedEvents
            .Where(h => h.eventID == e.eventID)
            .Select(h => h.hostName)
            .ToList();

        item.Participants = db.Registration.Count(r => r.eventID == e.eventID && r.joinType == JoinType.Participant);
        item.Volunteers = db.Registration.Count(r => r.eventID == e.eventID && r.joinType == JoinType.Volunteer);

        return item;
    }

    private string NextEventId()
    {
        int highest = 0;

        foreach (var id in db.Events.Select(e => e.eventID).ToList())
        {
            if (id.StartsWith("E") && int.TryParse(id.Substring(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return "E" + (highest + 1).ToString("000");   // E001, E002, E003...
    }

    // builds the history rows of one user (private, so it is not a page)
    private List<HistoryRow> BuildHistory(string userId)
    {
        var history = new List<HistoryRow>();

        var registrations = db.Registration.Where(r => r.userID == userId).ToList();

        foreach (var reg in registrations)
        {
            var ev = db.Events.Find(reg.eventID);
            if (ev == null) continue;

            var row = new HistoryRow
            {
                eventName = ev.eventName,
                eventDate = ev.eventDate,
                joinType = reg.joinType
            };

            // attendance is empty until an officer records it
            var attendance = db.Attendance.Find(reg.userID, reg.eventID);
            if (attendance != null)
            {
                row.attendanceStatus = attendance.attendanceStatus;
            }

            var contributions = db.Contribution
                .Where(c => c.userID == reg.userID && c.eventID == reg.eventID)
                .ToList();

            foreach (var c in contributions)
            {
                if (c.contribution != "None") row.contributions.Add(c.contribution);
            }

            history.Add(row);
        }

        return history.OrderByDescending(h => h.eventDate).ToList();
    }

    public IActionResult Scan(string id)
    {
        var ev = db.Events.Find(id);
        if (ev == null) return NotFound();

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Scan(string id, IFormFile? idImage)
    {
        var ev = db.Events.Find(id);
        if (ev == null) return NotFound();

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;

        // 1. check that a .jpg or .png was chosen
        if (idImage == null)
        {
            ViewBag.ResultMessage = "Please choose an image.";
            return View();
        }

        string ext = Path.GetExtension(idImage.FileName).ToLower();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
        {
            ViewBag.ResultMessage = "Please choose a .jpg or .png image.";
            return View();
        }

        // 2. read the text from the image
        string text = "";
        try
        {
            var memory = new MemoryStream();
            await idImage.CopyToAsync(memory);
            byte[] bytes = memory.ToArray();

            using PaddleOcrAll ocr = await PaddleOcrAll.LoadAsync(ChineseV6SmallModels.Default);
            using PixelBuffer image = ImageCodecs.Decode(bytes, PixelFormat.Bgr24, new DecodeOptions { ApplyOrientation = true });
            PaddleOcrResult result = ocr.Run(image.Pixels, image.Width, image.Height, image.Stride);

            text = result.Text.ToUpper();
        }
        catch (Exception)
        {
            ViewBag.ResultMessage = "Could not read the image. Try a clearer .jpg photo.";
            return View();
        }

        ViewBag.DetectedText = text;

        // 3. find the registered people whose name appears in the text
        var matches = new List<UserModel>();
        var registrations = db.Registration.Where(r => r.eventID == id).ToList();

        foreach (var reg in registrations)
        {
            var user = db.Users.Find(reg.userID);
            if (user == null) continue;

            bool allWordsFound = true;
            string[] nameWords = user.fullName.ToUpper().Split(' ');

            foreach (var word in nameWords)
            {
                if (word != "" && !text.Contains(word))
                {
                    allWordsFound = false;
                }
            }

            if (allWordsFound)
            {
                matches.Add(user);
            }
        }

        if (matches.Count == 0)
        {
            ViewBag.ResultMessage = "No registered person of this event matches the name on the ID.";
            return View();
        }

        if (matches.Count > 1)
        {
            ViewBag.ResultMessage = "More than one person matches. Record the attendance manually.";
            return View();
        }

        var person = matches[0];

        // 4. save the image in a private folder (not wwwroot)
        string folder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedIds");
        Directory.CreateDirectory(folder);

        string fileName = id + "_" + person.userID + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ext;
        using (var fileStream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
        {
            await idImage.CopyToAsync(fileStream);
        }

        // 5. write the upload and mark the person as present
        var upload = new IDUploadModel();
        upload.imageFileID = fileName;
        upload.detectedNameByOCR = person.fullName.ToUpper();
        db.IDUploads.Add(upload);

        var attendance = GetOrCreateAttendance(person.userID, id);
        attendance.attendanceStatus = AttendanceStatus.Present;
        attendance.imageFileID = fileName;
        attendance.recordedBy = User.Identity?.Name;
        attendance.dateRecorded = DateOnly.FromDateTime(DateTime.Today);
        if (attendance.officerNotes == null)
        {
            attendance.officerNotes = "Verified via ID (OCR)";
        }

        db.SaveChanges();

        ViewBag.ResultOk = true;
        ViewBag.ResultMessage = person.fullName + " was recorded as Present.";
        return View();
    }
}
