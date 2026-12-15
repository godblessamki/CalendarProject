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

    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    private static readonly (string Name, string Color, string Icon)[] DefaultCategories =
    [
        ("Meeting", "#2de2e6", "bi-people"),
        ("Heist", "#9d4edd", "bi-cash-stack"),
        ("Street Race", "#ff8c42", "bi-speedometer2"),
        ("Party", "#ff2e88", "bi-balloon"),
        ("Lay Low", "#ffd166", "bi-sun"),
        ("Other", "#8d99ae", "bi-tag")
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
        var admin = await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Tony", "Marlin", Roles.Admin, now);
        var manager = await EnsureUserAsync(userManager, ManagerEmail, ManagerPassword, "Rico", "Salazar", Roles.Manager, now);
        var user = await EnsureUserAsync(userManager, UserEmail, UserPassword, "Johnny", "Palm", Roles.User, now);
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

        // Demo user: the heists and the hideout
        var work = NewCalendar("Heists", "Jobs, planning sessions and getaways", "#2de2e6", users.UserId);
        var personal = NewCalendar("Hideout", "Private business and free time", "#ff2e88", users.UserId);

        var briefing = FirstInMonth(DayOfWeek.Monday, 9);
        NewEvent(work, "Crew Briefing", briefing, briefing.AddHours(1), "Meeting", "Safehouse, Ocean Beach",
            RecurrenceType.Weekly, monthStart.AddMonths(3).AddDays(-1));
        var planning = FirstInMonth(DayOfWeek.Wednesday, 10);
        NewEvent(work, "Heist Planning with Raul", planning, planning.AddMinutes(90), "Heist", "Garage on Washington Street",
            RecurrenceType.Weekly, monthStart.AddMonths(2).AddDays(-1));
        var showroom = NewEvent(work, "Grand Theft Auto: Showroom Job", At(3, 14), At(3, 15), "Heist", "Sunshine Autos");
        NewAllDayEvent(work, "Bank Robbery: Ocean View Bank", today.AddDays(10), 1, "Heist");

        var race = FirstInMonth(DayOfWeek.Saturday, 8);
        NewEvent(personal, "Street Race on Ocean Drive", race, race.AddHours(1), "Street Race", "Ocean Drive", RecurrenceType.Weekly);
        NewAllDayEvent(personal, "Rico's Birthday Party", today.AddDays(12), 1, "Party", RecurrenceType.Yearly);
        NewEvent(personal, "Drinks with Raul at the Malibu Club", At(5, 19, 30), At(5, 22), "Meeting", "Malibu Club");
        NewEvent(personal, "Money Laundering at the Car Wash", At(-4, 8), At(-4, 8, 30), "Other", "Washington Beach Car Wash");
        NewAllDayEvent(personal, "Laying Low in Key West", monthStart.AddMonths(1).AddDays(9), 7, "Lay Low");

        // Manager: the crew calendar (shared and accepted) and the mansion parties (shared, pending)
        var team = NewCalendar("Crew", "The crew's shared plans", "#ffd166", users.ManagerId);
        NewEvent(team, "Getaway Route Planning", At(2, 10), At(2, 11), "Meeting", "Back room of the Pole Position Club");
        var heist = NewAllDayEvent(team, "Heist with Raul", today.AddDays(14), 1, "Heist");

        var company = NewCalendar("Mansion Parties", "Parties for the whole organization", "#ff8c42", users.ManagerId);
        NewEvent(company, "Pool Party on Starfish Island", At(20, 18), At(20, 23), "Party", "The Mansion, Starfish Island");

        team.Shares.Add(new CalendarShare { SharedWithUserId = users.UserId, AccessLevel = ShareAccessLevel.ReadWrite, IsAccepted = true, SharedAt = utcNow.AddDays(-7) });
        company.Shares.Add(new CalendarShare { SharedWithUserId = users.UserId, AccessLevel = ShareAccessLevel.ReadOnly, IsAccepted = false, SharedAt = utcNow.AddHours(-3) });

        context.Calendars.AddRange(work, personal, team, company);

        context.Invitations.Add(new Invitation
        {
            Event = heist,
            InvitedUserId = users.UserId,
            InvitedByUserId = users.ManagerId,
            Status = InvitationStatus.Pending,
            Message = "Raul has the vans. Bring the masks and keep your phone off.",
            SentAt = utcNow.AddHours(-2)
        });

        const string managerName = "Rico Salazar";
        context.Notifications.AddRange(
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.CalendarShared,
                Message = $"{managerName} shared the calendar “{team.Name}” with you.",
                CreatedAt = utcNow.AddDays(-7),
                IsRead = true,
                ReadAt = utcNow.AddDays(-6)
            },
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.CalendarShared,
                Message = $"{managerName} shared the calendar “{company.Name}” with you.",
                CreatedAt = utcNow.AddHours(-3)
            },
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.EventInvitation,
                Event = heist,
                Message = $"{managerName} invited you to the event “{heist.Title}” ({heist.StartDate.ToString("MMM d, yyyy", English)}).",
                CreatedAt = utcNow.AddHours(-2)
            },
            new Notification
            {
                UserId = users.UserId,
                Type = NotificationType.EventReminder,
                Event = showroom,
                Message = $"Reminder: {showroom.Title} on {showroom.StartDate.ToString("MMM d, yyyy 'at' HH:mm", English)}.",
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
