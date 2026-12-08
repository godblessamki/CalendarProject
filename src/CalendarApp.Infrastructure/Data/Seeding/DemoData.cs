namespace CalendarApp.Infrastructure.Data.Seeding;

using CultureInfo = System.Globalization.CultureInfo;
using CalendarApp.Application.Common;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Demo accounts, default categories and sample content for development and the project defense.
/// Event dates are relative to the day of seeding so the current month always has data.
/// All-day events run from midnight of the first day to midnight after the last day (exclusive end).
/// </summary>
public static class DemoData
{
    public const string AdminEmail = "admin@calendar.app";
    public const string AdminPassword = "Admin123!";
    public const string ManagerEmail = "manager@calendar.app";
    public const string ManagerPassword = "Manager123!";
    public const string UserEmail = "user@calendar.app";
    public const string UserPassword = "User123!";

    /// <summary>Ids of the seeded demo accounts.</summary>
    public sealed record DemoUsers(string AdminId, string ManagerId, string UserId);

    private static readonly CultureInfo Slovak = CultureInfo.GetCultureInfo("sk-SK");

    private static readonly (string Name, string Color, string Icon)[] DefaultCategories =
    [
        ("Stretnutie", "#2de2e6", "bi-people"),
        ("Prednáška", "#9d4edd", "bi-mortarboard"),
        ("Šport", "#ff8c42", "bi-bicycle"),
        ("Narodeniny", "#ff2e88", "bi-gift"),
        ("Dovolenka", "#ffd166", "bi-sun"),
        ("Iné", "#8d99ae", "bi-tag")
    ];

    /// <summary>Adds the default categories when the table is empty.</summary>
    public static async Task SeedCategoriesAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        context.Categories.AddRange(DefaultCategories.Select(c => new Category { Name = c.Name, Color = c.Color, Icon = c.Icon }));
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Creates the three demo accounts when missing and makes sure each is in its role.</summary>
    public static async Task<DemoUsers> SeedUsersAsync(UserManager<ApplicationUser> userManager, TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var admin = await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Adam", "Administrátor", Roles.Admin, now);
        var manager = await EnsureUserAsync(userManager, ManagerEmail, ManagerPassword, "Mária", "Manažérová", Roles.Manager, now);
        var user = await EnsureUserAsync(userManager, UserEmail, UserPassword, "Jana", "Používateľová", Roles.User, now);
        return new DemoUsers(admin.Id, manager.Id, user.Id);
    }

    /// <summary>Adds calendars, events, shares, an invitation and notifications, only when no calendar exists yet.</summary>
    public static async Task SeedContentAsync(ApplicationDbContext context, DemoUsers users, TimeProvider timeProvider, CancellationToken cancellationToken = default)
    {
        if (await context.Calendars.AnyAsync(cancellationToken))
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var today = timeProvider.GetLocalNow().Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var categories = await context.Categories.ToDictionaryAsync(c => c.Name, cancellationToken);
        int? Category(string name) => categories.GetValueOrDefault(name)?.Id;

        DateTime At(int dayOffset, int hour, int minute = 0) => today.AddDays(dayOffset).AddHours(hour).AddMinutes(minute);
        DateTime FirstInMonth(DayOfWeek day, int hour, int minute = 0) =>
            monthStart.AddDays(((int)day - (int)monthStart.DayOfWeek + 7) % 7).AddHours(hour).AddMinutes(minute);

        Calendar NewCalendar(string name, string description, string color, string ownerId) => new()
        {
            Name = name,
            Description = description,
            Color = color,
            OwnerId = ownerId,
            CreatedAt = utcNow,
            UpdatedAt = utcNow
        };

        Event NewEvent(Calendar calendar, string title, DateTime start, DateTime end, string category,
            string? location = null, RecurrenceType recurrence = RecurrenceType.None, DateTime? recurrenceEnd = null, bool allDay = false)
        {
            var ev = new Event
            {
                Calendar = calendar,
                Title = title,
                StartDate = start,
                EndDate = end,
                IsAllDay = allDay,
                Location = location,
                Recurrence = recurrence,
                RecurrenceEndDate = recurrenceEnd,
                CategoryId = Category(category),
                CreatedAt = utcNow,
                UpdatedAt = utcNow
            };
            calendar.Events.Add(ev);
            return ev;
        }

        Event NewAllDayEvent(Calendar calendar, string title, DateTime firstDay, int days, string category,
            RecurrenceType recurrence = RecurrenceType.None) =>
            NewEvent(calendar, title, firstDay.Date, firstDay.Date.AddDays(days), category, recurrence: recurrence, allDay: true);

        // Demo user: work and personal calendars
        var work = NewCalendar("Práca", "Pracovné a študijné povinnosti", "#2de2e6", users.UserId);
        var personal = NewCalendar("Osobný", "Súkromné akcie a voľný čas", "#ff2e88", users.UserId);

        var standUp = FirstInMonth(DayOfWeek.Monday, 9);
        NewEvent(work, "Tímová porada", standUp, standUp.AddHours(1), "Stretnutie", "Zasadačka 2.14",
            RecurrenceType.Weekly, monthStart.AddMonths(3).AddDays(-1));
        var lecture = FirstInMonth(DayOfWeek.Wednesday, 10);
        NewEvent(work, "Prednáška: Webové aplikácie", lecture, lecture.AddMinutes(90), "Prednáška", "Aula A",
            RecurrenceType.Weekly, monthStart.AddMonths(2).AddDays(-1));
        var consultation = NewEvent(work, "Konzultácia s vedúcim práce", At(3, 14), At(3, 15), "Stretnutie", "Kancelária U5/210");
        NewAllDayEvent(work, "Odovzdanie semestrálneho projektu", today.AddDays(10), 1, "Iné");

        var run = FirstInMonth(DayOfWeek.Saturday, 8);
        NewEvent(personal, "Beh v parku", run, run.AddHours(1), "Šport", "Mestský park", RecurrenceType.Weekly);
        NewAllDayEvent(personal, "Narodeniny mamy", today.AddDays(12), 1, "Narodeniny", RecurrenceType.Yearly);
        NewEvent(personal, "Kino s priateľmi", At(5, 19, 30), At(5, 22), "Iné", "Cinema City");
        NewEvent(personal, "Zubár", At(-4, 8), At(-4, 8, 30), "Iné", "Poliklinika");
        NewAllDayEvent(personal, "Dovolenka v Chorvátsku", monthStart.AddMonths(1).AddDays(9), 7, "Dovolenka");

        // Manager: team calendar (shared and accepted) and company events (shared, pending)
        var team = NewCalendar("Tím", "Spoločný kalendár tímu", "#ffd166", users.ManagerId);
        NewEvent(team, "Plánovanie šprintu", At(2, 10), At(2, 11), "Stretnutie", "Online (Teams)");
        var teambuilding = NewAllDayEvent(team, "Teambuilding", today.AddDays(14), 1, "Šport");

        var company = NewCalendar("Firemné akcie", "Akcie pre celú firmu", "#ff8c42", users.ManagerId);
        NewEvent(company, "Vianočný večierok", At(20, 18), At(20, 23), "Iné", "Hotel Centrum");

        team.Shares.Add(new CalendarShare { SharedWithUserId = users.UserId, AccessLevel = ShareAccessLevel.ReadWrite, IsAccepted = true, SharedAt = utcNow.AddDays(-7) });
        company.Shares.Add(new CalendarShare { SharedWithUserId = users.UserId, AccessLevel = ShareAccessLevel.ReadOnly, IsAccepted = false, SharedAt = utcNow.AddHours(-3) });

        context.Calendars.AddRange(work, personal, team, company);

        context.Invitations.Add(new Invitation
        {
            Event = teambuilding,
            InvitedUserId = users.UserId,
            InvitedByUserId = users.ManagerId,
            Status = InvitationStatus.Pending,
            Message = "Pridáš sa? Bude aj grilovačka.",
            SentAt = utcNow.AddHours(-2)
        });

        const string managerName = "Mária Manažérová";
        context.Notifications.AddRange(
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.CalendarShared,
                Message = $"{managerName} s vami zdieľal kalendár „{team.Name}“.",
                CreatedAt = utcNow.AddDays(-7),
                IsRead = true,
                ReadAt = utcNow.AddDays(-6)
            },
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.CalendarShared,
                Message = $"{managerName} s vami zdieľal kalendár „{company.Name}“.",
                CreatedAt = utcNow.AddHours(-3)
            },
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.EventInvitation,
                Event = teambuilding,
                Message = $"{managerName} vás pozval na udalosť „{teambuilding.Title}“ ({teambuilding.StartDate.ToString("d. M. yyyy", Slovak)}).",
                CreatedAt = utcNow.AddHours(-2)
            },
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.EventReminder,
                Event = consultation,
                Message = $"Pripomienka: {consultation.Title} {consultation.StartDate.ToString("d. M. yyyy 'o' H:mm", Slovak)}.",
                CreatedAt = utcNow.AddHours(-1),
                RemindAt = utcNow.AddHours(-1),
                IsRead = true,
                ReadAt = utcNow.AddMinutes(-30)
            });

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager, string email, string password,
        string firstName, string lastName, string role, DateTime createdAt)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                CreatedAt = createdAt
            };
            ThrowIfFailed(await userManager.CreateAsync(user, password), email);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            ThrowIfFailed(await userManager.AddToRoleAsync(user, role), email);
        }

        return user;
    }

    private static void ThrowIfFailed(IdentityResult result, string email)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Demo user '{email}' could not be seeded: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }
    }
}
