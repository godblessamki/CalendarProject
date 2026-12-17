#!/usr/bin/env python3
"""Builds the design document: index.html, then the PDF through headless Chrome.

    python3 docs/design-document/build.py

Content follows plan.md and the code (entity configurations, InitialCreate migration).
"""
import calendar
import pathlib
import re
import subprocess

from kit import *

HERE = pathlib.Path(__file__).resolve().parent
PDF = HERE.parent / "Vice-City-Calendar-Design-Document.pdf"
IMG = HERE.parents[1] / "src/CalendarApp.Web/wwwroot/img"
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"


def art(name, x, y, w, h, fill=None):
    """One of the app's own scenery SVGs, inlined and optionally recoloured."""
    s = (IMG / name).read_text()
    if fill:
        s = re.sub(r'fill="#\w+"', f'fill="{fill}"', s)
    s = re.sub(r'width="\d+" height="\d+"', f'x="{x}" y="{y}" width="{w}" height="{h}" overflow="visible"', s, count=1)
    return s


SKY = ('<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6E86B4"/><stop offset=".38" stop-color="#9A7DAE"/>'
       '<stop offset=".7" stop-color="#C47FB0"/><stop offset="1" stop-color="#F4A98A"/></linearGradient>'
       '<linearGradient id="sun" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFD166"/><stop offset=".5" stop-color="#FF8A3D"/><stop offset="1" stop-color="#FF3EA5"/></linearGradient>'
       '<linearGradient id="sea" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8A4C86"/><stop offset=".5" stop-color="#3E2360"/><stop offset="1" stop-color="#1A1033"/></linearGradient>')


def sun(cx, cy, r, uid):
    cuts = "".join(f'<rect x="{cx-r}" y="{cy + r*f}" width="{2*r}" height="{r*g}" fill="#000"/>'
                   for f, g in ((.02, .025), (.18, .04), (.35, .055), (.53, .07), (.72, .085)))
    return (f'<mask id="{uid}"><rect x="{cx-r}" y="{cy-r}" width="{2*r}" height="{2*r}" fill="#fff"/>{cuts}</mask>'
            f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="url(#sun)" mask="url(#{uid})"/>')


def skyline(y, w, seed, fill, scale=1.0):
    """Art-deco blocks on the horizon; deterministic so rebuilds are identical."""
    import random
    rnd, x, o = random.Random(seed), 0, ""
    while x < w:
        bw, bh = rnd.randint(16, 38) * scale, rnd.randint(14, 66) * scale
        o += f'<rect x="{x:.1f}" y="{y-bh:.1f}" width="{bw:.1f}" height="{bh+1:.1f}" fill="{fill}"/>'
        if rnd.random() < .45:
            o += f'<rect x="{x+bw*.3:.1f}" y="{y-bh-8*scale:.1f}" width="{bw*.4:.1f}" height="{9*scale:.1f}" fill="{fill}"/>'
        if rnd.random() < .25:
            o += f'<rect x="{x+bw*.48:.1f}" y="{y-bh-24*scale:.1f}" width="1.6" height="{26*scale:.1f}" fill="{fill}"/>'
        x += bw + rnd.choice((0, 0, 3, 8)) * scale
    return o


def cover():
    waves = "".join(f'<rect x="{397-w/2+dx}" y="{y}" width="{w}" height="{h}" rx="{h/2}" fill="{c}" opacity="{op}"/>' for y, w, h, dx, c, op in (
        (752, 400, 4, 0, "#FFD166", .9), (768, 330, 4, 18, "#FF8A3D", .85), (785, 366, 5, -14, "#FF8A3D", .75), (804, 260, 5, 10, "#FF3EA5", .75),
        (825, 300, 5, -8, "#FF3EA5", .6), (848, 190, 5, 16, "#FF3EA5", .5), (872, 220, 5, -10, "#FF3EA5", .35), (898, 120, 5, 4, "#FF3EA5", .25)))
    title = ""
    for dy, s, size, x in ((268, "Vice City", 168, 397), (400, "Calendar", 168, 420)):
        for c, wd, op in (("#FF3EA5", 20, .14), ("#FF3EA5", 12, .25), ("#FF3EA5", 6, .9)):
            title += f'<text x="{x}" y="{dy}" class="yt" font-size="{size}" text-anchor="middle" fill="none" stroke="{c}" stroke-width="{wd}" stroke-linejoin="round" opacity="{op}">{s}</text>'
        title += f'<text x="{x}" y="{dy}" class="yt" font-size="{size}" text-anchor="middle" fill="#FFF4FB">{s}</text>'
    return f'''<section class="page"><svg width="794" height="1122" viewBox="0 0 794 1122"><defs>{SKY}</defs>
<rect width="794" height="742" fill="url(#sky)"/>{sun(397, 598, 208, "mc")}
{art("seagulls.svg", 70, 30, 240, 138)}{art("seagulls.svg", 560, 400, 170, 98)}
{skyline(742, 800, 7, "#8C5A8E", 1.25)}{skyline(742, 800, 21, "#5B2E63", .8)}
<rect y="741" width="794" height="381" fill="url(#sea)"/>{waves}
{art("palm-left.svg", -120, 420, 520, 724, "#2A1445")}{art("palm-right.svg", 428, 470, 480, 668, "#2A1445")}
<path d="M0,1122 V985 Q200,935 400,960 T794,945 V1122 Z" fill="#1A1033"/>
<g transform="rotate(-7 397 330)">{title}</g>
<text x="397" y="1000" class="anton" font-size="35" text-anchor="middle" fill="#F7F1FF">Design document</text>
<text x="397" y="1029" font-size="15" text-anchor="middle" fill="#FFD166" font-weight="600">Návrh webové aplikace projektu</text>
<text x="397" y="1066" font-size="13.5" text-anchor="middle" fill="#F7F1FF" font-weight="600">Samuel Kouřil, Adam S. Štefánik</text>
<text x="397" y="1085" font-size="12" text-anchor="middle" fill="#C9B8E0">December 2026</text></svg></section>'''


pages, toc = [], []   # each page: (title or None, html, opener)


def page(html, opener=None, title=None, small=""):
    if opener:
        toc.append((opener, small, len(pages) + 3))
    pages.append((opener, title, html))


def band(title, n):
    cy = 92 + n * 7
    return (f'<div class="band"><svg width="764" height="200" viewBox="0 0 764 200"><defs><linearGradient id="fade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1A1033" stop-opacity="0"/><stop offset="1" stop-color="#1A1033"/></linearGradient></defs>'
            f'<rect width="764" height="200" fill="url(#sky)"/><clipPath id="hz{n}"><rect width="764" height="178"/></clipPath><g clip-path="url(#hz{n})">{sun(575, cy, 74, f"m{n}")}</g>{skyline(178, 770, 30+n, "#6E3560", .75)}'
            f'{art("palm-right.svg", 570, 8, 175, 244, "#2A1445")}{art("seagulls.svg", 330, 14, 120, 70)}'
            f'<rect y="120" width="764" height="80" fill="url(#fade)"/></svg><div class="glow" aria-hidden="true">{title}</div><h1>{title}</h1></div>')


# ------------------------------------------------------------------ 1 requirements
FR = [
    ("F1", "Account and profile", "Register, sign in and out, edit the name and upload, replace or remove a profile image."),
    ("F2", "Calendars", "Own any number of calendars with a name, description and colour. Create, edit and delete them."),
    ("F3", "Events and recurrence", "Title, description, location, start and end, all-day flag and category. Repeat daily, weekly, monthly or yearly, optionally until a date. Recurring events are expanded into occurrences for the period on screen."),
    ("F4", "Categories", "Classify events with colour-coded categories: Meeting, Heist, Street Race, Party, Lay Low, Other."),
    ("F5", "Calendar sharing", "Share a calendar by e-mail as read-only, read-write or manage. The recipient accepts or declines. The owner or a manager of the calendar changes or revokes the share."),
    ("F6", "Event invitations", "Invite other users to an event. The invitee answers yes, no or maybe and the inviter is notified."),
    ("F7", "Notifications", "A bell in the navigation bar and a full page: calendar shared, invitation received, invitation answered, event reminder. Mark as read or delete."),
    ("F8", "Reminders", "Set a reminder a number of minutes before the first occurrence of an event."),
    ("F9", "Privacy", "Users see only their own calendars and what others have shared with them or invited them to."),
    ("F10", "Administration", "Managers and administrators work with all application data in a separate Admin Area. Only administrators manage users and roles."),
]
page('<p class="lead">Vice City Calendar is a web application for planning a life that involves other people. Each user keeps several calendars, shares them with exactly the rights they choose, invites others to events and is told when something changes.</p>'
     '<h2>What the system does</h2>' + "".join(f'<div class="fr"><span class="num">{a}</span><strong>{b}</strong><span>{c}</span></div>' for a, b, c in FR),
     opener="Functional requirements", small="What the system does, for whom, and within which limits")


def usecases():
    o = ""
    groups = [(0, 264, "Calendar application", PINK, ["Register and sign in", "Edit profile and image", "Manage own calendars", "Plan events and recurrence", "Share a calendar", "Invite to an event", "Answer an invitation", "Read notifications", "Set a reminder", "Accept or decline a share"]),
              (282, 180, "Admin Area: application data", ORANGE, ["See statistics", "Edit any calendar", "Edit any event", "Edit categories", "Edit shares and invitations", "Edit notifications"]),
              (480, 106, "Admin Area: critical settings", CYAN, ["Manage users", "Assign roles"])]
    actors = []
    for (y, h, name, c, cases), actor in zip(groups, ("User", "Manager", "Admin")):
        o += rect(150, y, 514, h, r=12, stroke=c, extra='stroke-width="1.4"') + t(168, y + 25, name, 14, c, cls="anton")
        for i, u in enumerate(cases):
            cx, cy = 286 + (i % 2) * 244, y + 56 + (i // 2) * 42
            o += f'<rect x="{cx-112}" y="{cy-16}" width="224" height="32" rx="16" fill="{NIGHT}" stroke="{c}" stroke-opacity=".7"/>' + t(cx, cy + 4, u, 11.5, anchor="middle", weight=500)
        ay = y + h / 2 - 10
        actors.append(ay)
        o += (f'<g stroke="{c}" stroke-width="2.4" fill="none" stroke-linecap="round"><circle cx="50" cy="{ay-24}" r="10"/><path d="M50,{ay-14} V{ay+12} M32,{ay-4} H68 M50,{ay+12} L36,{ay+32} M50,{ay+12} L64,{ay+32}"/></g>'
              + t(50, ay + 50, actor, 14, TEXT, "middle", "anton") + path([(76, ay), (150, ay)], c))
    for a, b in ((1, 0), (2, 1)):
        o += path([(50, actors[a] - 40), (50, actors[b] + 58)], MUTED, marker="tri-muted", width=1.5)
    return svg(664, 588, o, "Use case diagram")


page('<h1 class="plain">Use cases and roles</h1><figure>' + usecases() + '<figcaption>The hollow arrows are generalisation: a manager can do everything a user can, and an administrator everything a manager can.</figcaption></figure>'
     '<h2>Non-functional requirements</h2><div class="two"><ul><li>Every input is validated on the server, and in the browser where possible.</li><li>The interface is responsive, from a 390 px phone to a desktop.</li><li>The code contains no SQL. All data access is LINQ over EF Core.</li></ul>'
     '<ul><li>Important actions and failures are logged.</li><li>Automated tests run on every push and pull request.</li><li>Text contrast is at least 4.5 : 1 and reduced-motion settings are respected.</li></ul></div>')

Y, N = '<span class="yes">Yes</span>', '<span class="no">No</span>'


def ladder():
    steps = [("None", "Sees nothing", "#4A3A6B"), ("Read", "Views the calendar and its events", "#9A7DAE"), ("Write", "Creates, edits and deletes events, invites users", CYAN), ("Manage", "Edits the calendar and manages its shares", ORANGE), ("Owner", "Deletes the calendar, grants the Manage level", PINK)]
    o = ""
    for i, (n, d, c) in enumerate(steps):
        x, h = i * 134, 40 + i * 30
        o += f'<rect x="{x}" y="{170-h}" width="128" height="{h}" rx="7" fill="{c}"/>' + t(x + 11, 170 - h + 25, n, 17, TEXT if i == 0 else NIGHT, cls="anton")
        words, line, yy = d.split(), "", 190
        for w in words + [None]:
            if w is None or len(line) + len(w) > 20:
                o += t(x + 2, yy, line.strip(), 10.8, MUTED)
                yy, line = yy + 14, ""
            line += (w or "") + " "
    return svg(664, 236, o, "Calendar access levels")


page('<h1 class="plain">Who may do what</h1><p>Two independent checks protect the data. The <b>role</b> decides which part of the application a person may enter. The <b>access level</b> decides what they may do with one particular calendar.</p>'
     '<h2>Application roles</h2>' + table(["Permission", "User", "Manager", "Admin"], [
         ["Own calendars, events, shares, invitations", Y, Y, Y], ["Calendars shared with them", "By access level", "By access level", "By access level"],
         ["Admin Area with statistics", N, Y, Y], ["Edit all calendars, events and categories", N, Y, Y], ["Edit all shares, invitations and notifications", N, Y, Y],
         ["Create, edit and delete users", N, N, Y], ["Assign roles", N, N, Y], ["Read or change a stored password hash", N, N, N]], ["49%", "17%", "17%", "17%"], "center")
     + '<h2>Access to one calendar</h2><figure>' + ladder() + '<figcaption>Every step includes the rights of the steps before it. A share counts only after the recipient has accepted it.</figcaption></figure>'
     '<h2>How the rules are enforced</h2><ul><li>A fallback policy requires a signed-in user for every endpoint. Public pages must opt out with <code>[AllowAnonymous]</code>.</li>'
     '<li>Role rules are attributes on controllers. Ownership and share rules live in the services, in one place: <code>CalendarAccessResolver</code>.</li>'
     '<li>An invitee may read the detail of the event they were invited to, even without access to its calendar.</li>'
     '<li>An administrator cannot delete themselves, drop their own Admin role, or delete or demote the last administrator.</li>'
     '<li><code>AuthorizationTests</code> fail if an Admin controller forgets the base class or allows anonymous access.</li></ul>')


# ------------------------------------------------------------------ 2 architecture
def layers():
    def box(x, y, w, h, name, lines, c):
        return rect(x, y, w, h, r=12, stroke=c, extra='stroke-width="1.6"') + header(x, y, w, 34, name, c, 12) + "".join(t(x + 14, y + 55 + i * 17, s, 11.2) for i, s in enumerate(lines))
    o = box(0, 0, 664, 92, "Presentation: CalendarApp.Web", ["MVC controllers, Admin Area, Razor views, view components, wwwroot", "Program.cs: the only file that knows Infrastructure, for dependency injection"], PINK)
    o += box(0, 152, 400, 126, "Application: CalendarApp.Application", ["Service interfaces and implementations", "ViewModels, DTOs and entity mapping", "ServiceResult, CalendarAccess, validation attributes", "Interfaces for Identity and file storage"], ORANGE)
    o += box(0, 338, 400, 92, "Domain: CalendarApp.Domain", ["Entities, enums and lookup entities", "IRepository<T>, specific repositories, IUnitOfWork"], YELLOW)
    o += box(452, 200, 212, 230, "Infrastructure", ["ApplicationDbContext", "Fluent API configurations", "Migrations and seeding", "Repositories", "Unit of Work", "ApplicationUser (Identity)", "Account and user services", "LocalFileStorage"], CYAN)
    o += path([(200, 92), (200, 150)], PINK, marker="arr-pink", width=2.4) + path([(200, 278), (200, 336)], ORANGE, marker="arr-orange", width=2.4)
    o += path([(558, 92), (558, 198)], PINK, "6 5", marker="arr-pink", width=2) + t(548, 150, "DI only", 11, "#FF94CC", "end", weight=600)
    o += path([(452, 244), (402, 244)], CYAN, marker="arr-cyan", width=2.4) + path([(452, 384), (402, 384)], CYAN, marker="arr-cyan", width=2.4)
    return svg(664, 432, o, "Layer diagram")


page('<p class="lead">Four layers, one project each. Dependencies point inwards, so the domain knows nothing about the database, the web or Identity.</p><figure>' + layers()
     + '<figcaption>Solid arrows are project references. Infrastructure references Application because it implements interfaces defined there (<code>IAccountService</code>, <code>IUserService</code>, <code>IAdminUserService</code>, <code>IFileStorage</code>). Application never references Infrastructure.</figcaption></figure>'
     '<h2>Rules of the architecture</h2><div class="two"><ul><li><b>Everything goes through services.</b> Controllers pass the user id and the model to a service and translate its result to HTTP.</li><li><b>Controllers stay clean.</b> No <code>DbContext</code>, repository or Identity type appears in them.</li></ul>'
     '<ul><li><b>Repositories only stage changes.</b> The Unit of Work alone saves, so one service call commits as a whole.</li><li><b>Entities never leave the services.</b> Views receive ViewModels.</li></ul></div>',
     opener="Architecture", small="Layers, dependencies and the path of a request")


def sequence():
    xs = [42, 150, 302, 424, 524, 622]
    names = ["Browser", "SharesController", "CalendarShareService", "IUserService", "IUnitOfWork", "SQL Server"]
    cols = [MUTED, PINK, ORANGE, CYAN, YELLOW, CYAN]
    o = ""
    for x, n, c in zip(xs, names, cols):
        w = 92 if n != "CalendarShareService" else 122
        w = 84 if n in ("SQL Server", "Browser") else w
        o += f'<path d="M{x},30 V452" stroke="{c}" stroke-opacity=".45" stroke-dasharray="3 4"/>' + f'<rect x="{x-w/2}" y="0" width="{w}" height="30" rx="7" fill="{c}"/>' + t(x, 19, n, 10.3, NIGHT, "middle", weight=700)
    for x, a, b, c in ((1, 52, 440, PINK), (2, 110, 388, ORANGE), (4, 296, 362, YELLOW)):
        o += f'<rect x="{xs[x]-4}" y="{a}" width="8" height="{b-a}" rx="3" fill="{c}"/>'
    msgs = [(0, 1, 62, "POST Shares/Create", 0), (1, 1, 84, "check ModelState", 0), (1, 2, 120, "ShareAsync(model, userId)", 0), (2, 4, 150, "Calendars.GetByIdAsync(id)", 0), (2, 3, 184, "FindUserIdByEmailAsync", 0),
            (2, 4, 214, "CalendarShares.GetShareAsync(…)", 0), (2, 4, 244, "CalendarShares.AddAsync(share)", 0), (2, 4, 274, "Notifications.AddAsync(notification)", 0), (2, 4, 306, "SaveChangesAsync()", 0),
            (4, 5, 326, "2 × INSERT", 0), (5, 4, 352, "committed", 1), (2, 1, 382, "ServiceResult<int>", 1), (1, 0, 430, "redirect", 1)]
    for a, b, y, s, back in msgs:
        if a == b:
            o += t(xs[a] + 10, y + 3, s, 10, MUTED)
            continue
        d = 5 if b > a else -5
        p = [(xs[a] + d, y), (xs[b] - d, y)]
        o += path(p, MUTED if back else TEXT, "5 4" if back else "", 1.4, "arr-muted")
        o += t((p[0][0] + p[1][0]) / 2, y - 5, s, 9.8, MUTED if back else TEXT, "middle", "halo", 500)
    return svg(664, 456, o, "Sequence diagram: sharing a calendar")


page('<h1 class="plain">The path of a request</h1><p>Sharing a calendar touches every layer. The share and the notification for its recipient are staged separately but saved by a single call, so either both exist or neither does.</p><figure>' + sequence()
     + '</figure><h2>How a service answers</h2>' + table(["ServiceResult", "Meaning", "What the controller returns"], [
         ["<b>Success</b>", "The operation was saved, with a value where one is needed", "A view or a redirect with a status message"],
         ["<b>NotFound</b>", "The record does not exist", "404"], ["<b>Forbidden</b>", "The user lacks the access level", "Forbid, which leads to the access denied page"],
         ["<b>Invalid</b>", "A business rule failed, with the field it belongs to", "The form again, with errors in <code>ModelState</code>"]], ["20%", "42%", "38%"], "pinkhead")
     + '<h2>Services</h2>' + table(["Group", "Interfaces"], [
         ["User-facing", "<code>ICalendarService</code>, <code>IEventService</code>, <code>ICategoryService</code>, <code>ICalendarShareService</code>, <code>IInvitationService</code>, <code>INotificationService</code>, <code>IDashboardService</code>, <code>IProfileImageService</code>"],
         ["Admin", "<code>IAdminCalendarService</code>, <code>IAdminEventService</code>, <code>IAdminNotificationService</code>, <code>IAdminShareService</code>, <code>IAdminInvitationService</code>, <code>IAdminStatisticsService</code>, <code>IAdminUserService</code>"],
         ["Identity and files", "<code>IAccountService</code>, <code>IUserService</code>, <code>IFileStorage</code> (implemented in Infrastructure)"]], ["20%", "80%"], "orangehead"))


# ------------------------------------------------------------------ 3 classes
def classes():
    W = 200
    C = {}
    def c(k, x, y, secs, col, **kw):
        C[k] = Cls(x, y, W, k, secs, col, **kw)
    c("Calendar", 232, 0, [["Id : int", "Name : string", "Description : string?", "Color : string", "CreatedAt : DateTime", "UpdatedAt : DateTime", "OwnerId : string"], ["Events : Event [*]", "Shares : CalendarShare [*]"]], PINK)
    c("Event", 232, 252, [["Id : int", "Title : string", "Description : string?", "Location : string?", "StartDate : DateTime", "EndDate : DateTime", "IsAllDay : bool", "Recurrence : RecurrenceType", "RecurrenceEndDate : DateTime?", "CreatedAt : DateTime", "UpdatedAt : DateTime", "CalendarId : int", "CategoryId : int?"],
                           ["Calendar : Calendar", "Category : Category?", "Notifications : Notification [*]", "Invitations : Invitation [*]"]], PINK)
    c("CalendarShare", 0, 0, [["Id : int", "AccessLevel : ShareAccessLevel", "SharedAt : DateTime", "IsAccepted : bool", "CalendarId : int", "SharedWithUserId : string"], ["Calendar : Calendar"]], ORANGE)
    c("ShareAccessLevel", 0, 208, [["ReadOnly", "ReadWrite", "Manage"]], YELLOW, stereo="enum")
    c("Category", 0, 340, [["Id : int", "Name : string", "Color : string", "Icon : string?"], ["Events : Event [*]"]], ORANGE)
    c("RecurrenceType", 0, 506, [["None", "Daily", "Weekly", "Monthly", "Yearly"]], YELLOW, stereo="enum")
    c("Notification", 464, 0, [["Id : int", "Message : string", "CreatedAt : DateTime", "ReadAt : DateTime?", "IsRead : bool", "Type : NotificationType", "RemindAt : DateTime?", "UserId : string", "EventId : int?"], ["Event : Event?"]], ORANGE)
    c("NotificationType", 464, 254, [["EventReminder", "EventInvitation", "InvitationResponse", "CalendarShared", "System"]], YELLOW, stereo="enum")
    c("Invitation", 464, 408, [["Id : int", "Status : InvitationStatus", "SentAt : DateTime", "RespondedAt : DateTime?", "Message : string?", "EventId : int", "InvitedUserId : string", "InvitedByUserId : string"], ["Event : Event"]], ORANGE)
    c("InvitationStatus", 464, 648, [["Pending", "Accepted", "Declined", "Tentative"]], YELLOW, stereo="enum")
    c("ApplicationUser", 232, 606, [["FirstName : string", "LastName : string", "ProfileImagePath : string?", "CreatedAt : DateTime"], ["Calendars : Calendar [*]", "SharedCalendars : CalendarShare [*]", "Notifications : Notification [*]", "Invitations : Invitation [*]"]], CYAN, stereo="Identity", dashed=True)
    o = "".join(x.draw() for x in C.values())
    def assoc(p, m1, m2, filled=True):
        s = path(p, PINK) + diamond(p, PINK, filled)
        (x0, y0), (x1, y1) = p[0], p[-1]
        return s
    cal, ev, sh, cat, no, inv = (C[k] for k in ("Calendar", "Event", "CalendarShare", "Category", "Notification", "Invitation"))
    o += assoc([(232, 80), (200, 80)], 1, "*") + t(205, 74, "*", 13, weight=700)
    o += assoc([(332, cal.bottom), (332, 252)], 1, "*") + t(340, cal.bottom + 14, "1", 11, weight=700) + t(340, 247, "*", 13, weight=700)
    o += assoc([(432, 300), (448, 300), (448, 190), (464, 190)], "0..1", "*", False) + t(452, 184, "*", 13, weight=700) + t(434, 317, "0..1", 9.5, weight=700)
    o += assoc([(432, 500), (464, 500)], 1, "*") + t(454, 494, "*", 13, weight=700)
    o += assoc([(200, 400), (232, 400)], "0..1", "*", False) + t(222, 394, "*", 13, weight=700) + t(203, 418, "0..1", 9.5, weight=700)
    for p in ([(100, sh.bottom), (100, 206)], [(232, 560), (202, 560)], [(564, no.bottom), (564, 252)], [(564, inv.bottom), (564, 646)]):
        o += path(p, YELLOW, "5 4", 1.4, "arr-yellow")
    o += t(221, 94, "1", 11, weight=700) + t(435, 518, "1", 11, weight=700)
    for i, l in enumerate(("ApplicationUser lives in", "Infrastructure. Domain classes", "refer to it only by a string id,", "so they never depend on Identity.")):
        o += t(0, 690 + i * 17, l, 11.5, MUTED)
    o += path([(188, 702), (228, 702)], MUTED, "3 4", 1.4)
    return svg(664, 786, o, "Class diagram of the domain")


page('<p class="lead">Six domain classes carry the whole model, and four enums give their states a fixed vocabulary.</p><figure>' + classes()
     + '</figure>', opener="Class design", small="Domain model, repositories and the Unit of Work")


def patterns():
    o = rect(0, 0, 664, 296, "rgba(255,209,102,.05)", YELLOW, 12) + t(14, 22, "Domain", 14, YELLOW, cls="anton")
    o += rect(0, 352, 664, 210, "rgba(45,226,230,.05)", CYAN, 12) + t(14, 552, "Infrastructure", 14, CYAN, cls="anton")
    a = Cls(16, 34, 236, "IRepository<T>", [["GetByIdAsync(id) : T?", "GetAllAsync() : T [*]", "GetPagedAsync(filter, order, page) : PagedResult<T>", "CountAsync(filter) : int", "AddAsync(entity) : T", "Update(entity)", "Delete(entity)"]], YELLOW, "interface")
    a.sections[0][2] = "GetPagedAsync(…) : PagedResult<T>"
    b = Cls(16, 222, 236, "Six specific interfaces", [["ICalendarRepository, IEventRepository, …"]], YELLOW, "interface")
    u = Cls(404, 34, 244, "IUnitOfWork", [["Calendars : ICalendarRepository", "Events : IEventRepository", "Categories : ICategoryRepository", "Notifications : INotificationRepository", "CalendarShares : ICalendarShareRepository", "Invitations : IInvitationRepository"],
                                        ["Repository<T>() : IRepository<T>", "SaveChangesAsync() : int", "BeginTransactionAsync()", "CommitTransactionAsync()", "RollbackTransactionAsync()"]], YELLOW, "interface")
    r = Cls(16, 372, 236, "Repository<T>", [["_context : DbContext", "_dbSet : DbSet<T>"]], CYAN)
    s = Cls(16, 478, 236, "Six specific repositories", [["CalendarRepository, EventRepository, …"]], CYAN)
    g = Cls(404, 478, 244, "UnitOfWork<TContext>", [["abstract, works with any DbContext"]], CYAN, "abstract")
    h = Cls(404, 372, 244, "ApplicationUnitOfWork", [["TContext = ApplicationDbContext"]], CYAN)
    o += "".join(x.draw() for x in (a, b, u, r, s, g, h))
    o += path([(134, b.y), (134, a.bottom + 2)], YELLOW, marker="tri-yellow") + path([(134, s.y), (134, r.bottom + 2)], CYAN, marker="tri-cyan") + path([(526, h.bottom), (526, g.y - 2)], CYAN, marker="tri-cyan")
    o += path([(252, 400), (310, 400), (310, 110), (254, 110)], CYAN, "6 4", marker="tri-cyan") + path([(252, 506), (284, 506), (284, 250), (254, 250)], CYAN, "6 4", marker="tri-cyan")
    o += path([(526, 372), (526, u.bottom + 2)], CYAN, "6 4", marker="tri-cyan")
    o += path([(404, 90), (328, 90), (328, 70), (254, 70)], MUTED, "3 4", 1.5, "arr-muted") + t(368, 84, "exposes", 10, MUTED, "middle")
    return svg(664, 564, o, "Repository and Unit of Work classes")


page('<h1 class="plain">Repositories and Unit of Work</h1><p>Interfaces belong to the domain, implementations to the infrastructure. All repositories of one Unit of Work share a change tracker, which is what makes a save atomic.</p><figure>' + patterns()
     + '<figcaption>Dashed arrows with a hollow head mean “implements”, solid ones “inherits from”. A second database would get its own subclass of <code>UnitOfWork&lt;TContext&gt;</code> and its own interface.</figcaption></figure>'
     '<h2>Decisions in the class model</h2><ul><li><b>Identity stays out of the domain.</b> Entities refer to people only by a string id (<code>OwnerId</code>, <code>SharedWithUserId</code>, <code>InvitedUserId</code>, <code>InvitedByUserId</code>, <code>UserId</code>). <code>ApplicationUser</code> extends <code>IdentityUser</code> and lives in Infrastructure.</li>'
     '<li><b>Two kinds of time.</b> Audit times (<code>CreatedAt</code>, <code>SentAt</code>, <code>ReadAt</code>) are UTC. Event dates are local wall-clock times, so a 9:00 meeting stays at 9:00.</li>'
     '<li><b>All-day events have an exclusive end.</b> They run from midnight of the first day to midnight after the last one.</li>'
     '<li><b>Time is injected.</b> Services read it from <code>TimeProvider</code>, so tests can fix the clock.</li>'
     '<li><b>ViewModels are separate classes</b> for the user pages, the Admin Area and paging (<code>PagedViewModel&lt;T&gt;</code>), with hand-written mapping in <code>Application/Mapping</code>.</li></ul>')

# ------------------------------------------------------------------ 4 database
I, S450, D, B = "int", "nvarchar(450)", "datetime2", "bit"


def er():
    T = {}
    def tb(x, y, name, rows, col):
        T[name] = Table(x, y, 196, name, rows, col)
    tb(234, 0, "AspNetUsers", [("Id", S450, "PK"), ("Email", "nvarchar(256)", ""), ("FirstName", "nvarchar(100)", ""), ("LastName", "nvarchar(100)", ""), ("ProfileImagePath", "nvarchar(500)", ""), ("CreatedAt", D, "")], CYAN)
    tb(234, 214, "Calendars", [("Id", I, "PK"), ("OwnerId", S450, "FK"), ("Name", "nvarchar(100)", ""), ("Description", "nvarchar(500)", ""), ("Color", "nvarchar(20)", ""), ("CreatedAt", D, ""), ("UpdatedAt", D, "")], PINK)
    tb(234, 446, "Events", [("Id", I, "PK"), ("CalendarId", I, "FK"), ("CategoryId", I, "FK"), ("Recurrence", I, "FK"), ("Title", "nvarchar(200)", ""), ("Description", "nvarchar(2000)", ""), ("Location", "nvarchar(255)", ""), ("StartDate", D, ""), ("EndDate", D, ""), ("IsAllDay", B, ""), ("RecurrenceEndDate", D, ""), ("CreatedAt", D, ""), ("UpdatedAt", D, "")], PINK)
    tb(0, 30, "ShareAccessLevels", [("Id", I, "PK"), ("Name", "nvarchar(50)", "")], YELLOW)
    tb(0, 190, "CalendarShares", [("Id", I, "PK"), ("SharedWithUserId", S450, "FK"), ("CalendarId", I, "FK"), ("AccessLevel", I, "FK"), ("IsAccepted", B, ""), ("SharedAt", D, "")], ORANGE)
    tb(0, 484, "Categories", [("Id", I, "PK"), ("Name", "nvarchar(50)", ""), ("Color", "nvarchar(20)", ""), ("Icon", "nvarchar(50)", "")], ORANGE)
    tb(0, 652, "RecurrenceTypes", [("Id", I, "PK"), ("Name", "nvarchar(50)", "")], YELLOW)
    tb(468, 0, "NotificationTypes", [("Id", I, "PK"), ("Name", "nvarchar(50)", "")], YELLOW)
    tb(468, 124, "Notifications", [("Id", I, "PK"), ("UserId", S450, "FK"), ("EventId", I, "FK"), ("Type", I, "FK"), ("Message", "nvarchar(500)", ""), ("IsRead", B, ""), ("ReadAt", D, ""), ("RemindAt", D, ""), ("CreatedAt", D, "")], ORANGE)
    tb(468, 446, "Invitations", [("Id", I, "PK"), ("InvitedUserId", S450, "FK"), ("EventId", I, "FK"), ("Status", I, "FK"), ("InvitedByUserId", S450, ""), ("Message", "nvarchar(500)", ""), ("SentAt", D, ""), ("RespondedAt", D, "")], ORANGE)
    tb(468, 690, "InvitationStatuses", [("Id", I, "PK"), ("Name", "nvarchar(50)", "")], YELLOW)
    u, c, ev, sh, ca, no, inv = (T[k] for k in ("AspNetUsers", "Calendars", "Events", "CalendarShares", "Categories", "Notifications", "Invitations"))
    o = "".join(x.draw() for x in T.values())
    o += rel([(332, u.bottom), (332, c.y)], "cascade") + rel([(332, c.bottom), (332, ev.y)], "cascade")
    y = sh.row("SharedWithUserId"); o += rel([(234, 80), (215, 80), (215, y), (196, y)], "restrict")
    y = sh.row("CalendarId"); o += rel([(234, y), (196, y)], "cascade")
    y = no.row("UserId"); o += rel([(430, 50), (452, 50), (452, y), (468, y)], "restrict")
    y = inv.row("InvitedUserId"); o += rel([(430, 110), (441, 110), (441, y), (468, y)], "restrict")
    y = no.row("EventId"); o += rel([(430, ev.y + 14), (453, ev.y + 14), (453, y), (468, y)], "cascade", True)
    y = inv.row("EventId"); o += rel([(430, y), (468, y)], "cascade")
    y = ev.row("CategoryId"); o += rel([(196, y), (234, y)], "setnull", True)
    y, y2 = ev.row("Recurrence"), T["RecurrenceTypes"].row("Id"); o += rel([(196, y2), (215, y2), (215, y), (234, y)], "restrict")
    o += rel([(98, T["ShareAccessLevels"].bottom), (98, sh.y)], "restrict") + rel([(566, T["NotificationTypes"].bottom), (566, no.y)], "restrict") + rel([(566, 690), (566, inv.bottom)], "restrict")
    return svg(664, 766, o, "Entity relationship diagram")


page('<p class="key"><span><i style="background:#FF3EA5"></i>Delete cascades</span><span><i style="background:#2DE2E6"></i>Delete restricted</span><span><i style="background:#FFD166"></i>Delete sets null</span><span>Bar: one, circle: optional, fork: many</span></p><figure>' + er()
     + '<figcaption><code>Invitations.InvitedByUserId</code> is deliberately a plain indexed column without a foreign key. The remaining Identity columns and tables are the standard ones.</figcaption></figure>',
     opener="Database design", small="Entity relationship diagram, data dictionary, keys and indexes")


def dic(name, rows, cls):
    return table([name, "Type", "Null", "Key and meaning"], rows, ["25%", "19%", "9%", "47%"], "dict " + cls)


ny, nn = "Yes", "No"
page('<h1 class="plain">Data dictionary</h1>'
     + dic("Calendars", [["Id", I, nn, "Primary key, identity"], ["OwnerId", S450, nn, "FK to AspNetUsers, cascade"], ["Name", "nvarchar(100)", nn, "Name of the calendar"], ["Description", "nvarchar(500)", ny, "Free text"], ["Color", "nvarchar(20)", nn, "Colour chosen by the owner"], ["CreatedAt, UpdatedAt", D, nn, "Audit times, UTC"]], "pinkhead")
     + dic("Events", [["Id", I, nn, "Primary key, identity"], ["CalendarId", I, nn, "FK to Calendars, cascade"], ["CategoryId", I, ny, "FK to Categories, set null"], ["Recurrence", I, nn, "FK to RecurrenceTypes, restrict"], ["Title", "nvarchar(200)", nn, "Title of the event"], ["Description", "nvarchar(2000)", ny, "Free text"], ["Location", "nvarchar(255)", ny, "Where it takes place"], ["StartDate, EndDate", D, nn, "Local time, end exclusive for all-day events"], ["IsAllDay", B, nn, "Event without times"], ["RecurrenceEndDate", D, ny, "Last day of the repetition, inclusive"], ["CreatedAt, UpdatedAt", D, nn, "Audit times, UTC"]], "pinkhead")
     + dic("Categories", [["Id", I, nn, "Primary key, identity"], ["Name", "nvarchar(50)", nn, "Name of the category"], ["Color", "nvarchar(20)", nn, "Background of the event chip"], ["Icon", "nvarchar(50)", ny, "Bootstrap Icons class"]], "orangehead")
     + dic("CalendarShares", [["Id", I, nn, "Primary key, identity"], ["CalendarId", I, nn, "FK to Calendars, cascade"], ["SharedWithUserId", S450, nn, "FK to AspNetUsers, restrict"], ["AccessLevel", I, nn, "FK to ShareAccessLevels, restrict"], ["IsAccepted", B, nn, "The recipient has accepted"], ["SharedAt", D, nn, "UTC"]], "orangehead"))
page(dic("Invitations", [["Id", I, nn, "Primary key, identity"], ["EventId", I, nn, "FK to Events, cascade"], ["InvitedUserId", S450, nn, "FK to AspNetUsers, restrict"], ["InvitedByUserId", S450, nn, "Who sent it, no foreign key"], ["Status", I, nn, "FK to InvitationStatuses, restrict"], ["Message", "nvarchar(500)", ny, "Personal note to the invitee"], ["SentAt", D, nn, "UTC"], ["RespondedAt", D, ny, "UTC, empty until answered"]], "orangehead")
     + dic("Notifications", [["Id", I, nn, "Primary key, identity"], ["UserId", S450, nn, "FK to AspNetUsers, restrict"], ["EventId", I, ny, "FK to Events, cascade"], ["Type", I, nn, "FK to NotificationTypes, restrict"], ["Message", "nvarchar(500)", nn, "Text shown to the user"], ["IsRead", B, nn, "Drives the unread badge"], ["ReadAt", D, ny, "UTC"], ["RemindAt", D, ny, "Reminders stay hidden until this moment"], ["CreatedAt", D, nn, "UTC"]], "orangehead")
     + dic("AspNetUsers (own columns)", [["FirstName, LastName", "nvarchar(100)", nn, "Name shown to other users"], ["ProfileImagePath", "nvarchar(500)", ny, "Path under the web root"], ["CreatedAt", D, nn, "UTC"]], "")
     + '<h2>Lookup tables</h2><p>Each enum has a table seeded from its values, so the database itself rejects an unknown state. Adding a value needs a migration.</p>'
     + table(["Table", "Rows"], [["RecurrenceTypes", "0 None, 1 Daily, 2 Weekly, 3 Monthly, 4 Yearly"], ["ShareAccessLevels", "0 ReadOnly, 1 ReadWrite, 2 Manage"], ["InvitationStatuses", "0 Pending, 1 Accepted, 2 Declined, 3 Tentative"], ["NotificationTypes", "0 EventReminder, 1 EventInvitation, 2 InvitationResponse, 3 CalendarShared, 4 System"]], ["28%", "72%"], "dict yellowhead")
     + '<h2>Indexes</h2>' + table(["Table", "Indexed columns"], [["Calendars", "OwnerId"], ["Events", "CalendarId, CategoryId, StartDate, EndDate, Recurrence"], ["CalendarShares", "<b>CalendarId + SharedWithUserId (unique)</b>, SharedWithUserId, AccessLevel"], ["Invitations", "<b>EventId + InvitedUserId (unique)</b>, InvitedUserId, InvitedUserId + Status, InvitedByUserId, Status"], ["Notifications", "UserId, UserId + IsRead, EventId, Type"]], ["28%", "72%"], "dict")
     + '<p>The two unique indexes guarantee one share per calendar and user, and one invitation per event and user.</p>', title="Data dictionary")


def cascade():
    o = ""
    def n(x, y, s, c, w=118):
        return f'<rect x="{x-w/2}" y="{y-17}" width="{w}" height="34" rx="17" fill="{c}"/>' + t(x, y + 5, s, 12.5, NIGHT, "middle", "anton")
    o += path([(130, 110), (206, 110)], PINK, marker="arr-pink", width=2.6) + path([(326, 110), (402, 110)], PINK, marker="arr-pink", width=2.6)
    o += path([(480, 94), (540, 46)], PINK, marker="arr-pink", width=2.6) + path([(480, 126), (540, 174)], PINK, marker="arr-pink", width=2.6) + path([(267, 127), (267, 190)], PINK, marker="arr-pink", width=2.6)
    o += path([(70, 92), (70, 18), (540, 18)], CYAN, "7 5", 2, "arr-cyan") + path([(70, 128), (70, 208), (206, 208)], CYAN, "7 5", 2, "arr-cyan") + path([(55, 128), (55, 240), (600, 240), (600, 194)], CYAN, "7 5", 2, "arr-cyan")
    o += n(70, 110, "User", CYAN) + n(267, 110, "Calendar", PINK) + n(463, 110, "Event", PINK) + n(600, 30, "Notification", ORANGE) + n(600, 176, "Invitation", ORANGE) + n(267, 208, "Share", ORANGE)
    return svg(664, 250, o, "Cascade paths")


page('<h1 class="plain">Keys and delete behaviour</h1><p>SQL Server refuses a schema in which one table can be reached from another through two cascading paths. A user already reaches every dependent table through their calendars, so the direct links have to be restricted.</p><figure>' + cascade()
     + '<figcaption>Solid pink paths cascade in the database. The dashed cyan ones are restricted: <code>AdminUserService</code> removes those rows itself and then deletes the user, all in one transaction.</figcaption></figure>'
     + table(["Foreign key", "References", "On delete", "Why"], [["Calendars.OwnerId", "AspNetUsers", "Cascade", "A calendar cannot exist without an owner"], ["Events.CalendarId", "Calendars", "Cascade", "Events belong to their calendar"], ["Events.CategoryId", "Categories", "Set null", "The event survives, only without a category"], ["CalendarShares.CalendarId", "Calendars", "Cascade", "A share of nothing has no meaning"], ["Invitations.EventId", "Events", "Cascade", "The same for an invitation"], ["Notifications.EventId", "Events", "Cascade", "Removes reminders of a deleted event"],
         ["CalendarShares.SharedWithUserId<br>Invitations.InvitedUserId<br>Notifications.UserId", "AspNetUsers", "Restrict", "Avoids the second cascade path"], ["Recurrence, AccessLevel, Status, Type", "Lookup tables", "Restrict", "A state in use cannot disappear"]], ["34%", "17%", "13%", "36%"], "pinkhead")
     + '<h2>Code-First and migrations</h2><div class="two"><ul><li>The schema comes from the classes: one <code>IEntityTypeConfiguration&lt;T&gt;</code> per entity and the <code>InitialCreate</code> migration.</li><li>The provider is SQL Server: LocalDB on Windows, a Docker container elsewhere.</li></ul><ul><li>At startup <code>DbInitializer</code> applies migrations, creates the roles and seeds demo data.</li><li>Every step can be repeated safely. If the database is missing, the failure is logged and the application still starts.</li></ul></div>')


# ------------------------------------------------------------------ 5 behaviour
def states():
    def n(x, y, s, c, w=104):
        return f'<rect x="{x-w/2}" y="{y-16}" width="{w}" height="32" rx="16" fill="{c}"/>' + t(x, y + 5, s, 12.5, NIGHT, "middle", "anton")
    def start(x, y):
        return f'<circle cx="{x}" cy="{y}" r="7" fill="{TEXT}"/>'
    def end(x, y):
        return f'<circle cx="{x}" cy="{y}" r="9" fill="none" stroke="{TEXT}" stroke-width="1.6"/><circle cx="{x}" cy="{y}" r="5" fill="{TEXT}"/>'
    o = t(0, 14, "Invitation", 15, "#FF94CC", cls="anton") + start(10, 96) + path([(18, 96), (104, 96)], MUTED, marker="arr-muted") + t(60, 88, "invite", 10.5, MUTED, "middle")
    o += rect(286, 22, 226, 150, "rgba(255,255,255,.04)", "rgba(255,255,255,.3)", 12) + path([(210, 96), (284, 96)], MUTED, marker="arr-muted") + t(247, 88, "answer", 10.5, MUTED, "middle")
    o += n(158, 96, "Pending", YELLOW) + n(399, 48, "Accepted", CYAN, 130) + n(399, 97, "Tentative", ORANGE, 130) + n(399, 146, "Declined", PINK, 130)
    o += path([(512, 96), (634, 96)], MUTED, marker="arr-muted") + t(570, 88, "cancel", 10.5, MUTED, "middle") + end(645, 96) + path([(158, 112), (158, 188), (645, 188), (645, 107)], MUTED, marker="arr-muted") + t(230, 183, "cancel", 10.5, MUTED, "middle")
    y = 250
    o += t(0, y - 26, "Share", 15, "#FF94CC", cls="anton") + start(10, y + 14) + path([(18, y + 14), (104, y + 14)], MUTED, marker="arr-muted") + t(60, y + 6, "share", 10.5, MUTED, "middle") + n(158, y + 14, "Waiting", YELLOW)
    o += path([(210, y + 14), (345, y + 14)], MUTED, marker="arr-muted") + t(277, y + 6, "accept", 10.5, MUTED, "middle") + n(399, y + 14, "Active", CYAN) + path([(451, y + 14), (634, y + 14)], MUTED, marker="arr-muted") + t(542, y + 6, "revoke or leave", 10.5, MUTED, "middle") + end(645, y + 14)
    o += path([(158, y + 30), (158, y + 54), (645, y + 54), (645, y + 25)], MUTED, marker="arr-muted") + t(250, y + 49, "decline or revoke", 10.5, MUTED, "middle")
    y = 358
    o += t(0, y - 26, "Reminder", 15, "#FF94CC", cls="anton") + start(10, y + 14) + path([(18, y + 14), (104, y + 14)], MUTED, marker="arr-muted") + t(60, y + 6, "save event", 10.5, MUTED, "middle") + n(158, y + 14, "Hidden", "#9A7DAE")
    o += path([(210, y + 14), (345, y + 14)], MUTED, marker="arr-muted") + t(277, y + 6, "RemindAt reached", 10.5, MUTED, "middle") + n(399, y + 14, "Unread", PINK) + path([(451, y + 14), (572, y + 14)], MUTED, marker="arr-muted") + t(512, y + 6, "open", 10.5, MUTED, "middle") + n(618, y + 14, "Read", CYAN, 88)
    return svg(664, 394, o, "State diagrams")


def recurrence():
    o, m = "", ["31 Jan", "28 Feb", "31 Mar", "30 Apr", "31 May", "30 Jun"]
    naive = ["31 Jan", "28 Feb", "28 Mar", "28 Apr", "28 May", "28 Jun"]
    for row, (vals, c, lab) in enumerate(((m, CYAN, "From the original start"), (naive, "#8D7BAA", "From the previous one"))):
        y = 30 + row * 74
        o += t(0, y - 15, lab, 11.5, TEXT, weight=600) + path([(0, y + 18), (664, y + 18)], c, width=2)
        for i, v in enumerate(vals):
            x = 54 + i * 111
            o += f'<rect x="{x-38}" y="{y+2}" width="76" height="32" rx="7" fill="{c}"/>' + t(x, y + 23, v, 13.5, NIGHT, "middle", "anton")
    return svg(664, 142, o, "Monthly recurrence from 31 January 2027")


page('<p class="lead">Three small life cycles drive sharing, invitations and reminders.</p><figure>' + states()
     + '<figcaption>An invitee may change their answer at any time, and each answer notifies the inviter. Cancelling, declining or revoking deletes the row.</figcaption></figure>'
     '<h2>Recurring events</h2><p>A recurring event is one row. <code>RecurrenceExpander</code> works out its occurrences only for the period on screen, always counting from the original start. A meeting on the 31st therefore returns to the 31st after a short month.</p><figure>' + recurrence()
     + '<figcaption>A monthly event starting on 31 January 2027. The upper row is what the application does, the lower one is the drift it avoids.</figcaption></figure>'
     '<h2>Reminders without a background job</h2><p>The reminder row is created with the event and stays hidden until <code>RemindAt</code>. Changing an event moves the editor’s own reminder, deleting it removes all of them.</p>',
     opener="Behaviour", small="Life cycles of invitations, shares and reminders, recurrence")


# ------------------------------------------------------------------ 6 UI
def month():
    cats = dict(Meeting="#2de2e6", Heist="#9d4edd", Race="#ff8c42", Party="#ff2e88", Other="#8d99ae")
    heists, hide, crew = "#2de2e6", "#ff2e88", "#ffd166"
    ev = {}
    def add(d, s, cat, cal):
        ev.setdefault(d, []).append((s, cats[cat], cal))
    for d in (7, 14, 21, 28): add(d, "09:00 Crew Briefing", "Meeting", heists)
    for d in (2, 9, 16, 23, 30): add(d, "10:00 Heist Planning with Raul", "Heist", heists)
    for d in (5, 12, 19, 26): add(d, "08:00 Street Race on Ocean Drive", "Race", hide)
    for d, *r in ((13, "08:00 Money Laundering", "Other", hide), (19, "10:00 Getaway Route Planning", "Meeting", crew), (20, "14:00 Showroom Job", "Heist", heists), (22, "19:30 Drinks with Raul", "Meeting", hide), (27, "Bank Robbery", "Heist", heists), (29, "Rico’s Birthday Party", "Party", hide), (31, "Heist with Raul", "Heist", crew)):
        add(d, *r)
    o = "".join(f'<div class="wd">{d}</div>' for d in ("Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"))
    for day in calendar.Calendar().itermonthdates(2026, 12):
        inm = day.month == 12
        chips = "".join(f'<div class="ev" style="background:{c};border-color:{b};color:{"#fff" if c == "#9d4edd" else NIGHT}">{e(s)}</div>' for s, c, b in (ev.get(day.day, []) if inm else []))
        o += f'<div class="d{"" if inm else " out"}{" today" if inm and day.day == 17 else ""}"><u>{day.day}</u>{chips}</div>'
    return ('<div class="mock"><div class="top"><span class="anton" style="font-size:22px">December 2026</span><span style="font-size:11.5px;font-weight:600">'
            '<span style="background:linear-gradient(90deg,#FF3EA5,#FF8A3D);color:#1A1033;border-radius:20px;padding:4px 13px">Month</span>&ensp;&ensp;Week&ensp;&ensp;Day</span></div><div class="cal">' + o + '</div></div>')


SW = [("Neon pink", PINK, 0), ("Neon cyan", CYAN, 0), ("Neon orange", ORANGE, 0), ("Neon yellow", YELLOW, 0), ("Sky top", "#6E86B4", 0), ("Sky pink", "#C47FB0", 0), ("Horizon", "#F4A98A", 0), ("Night", "#0F0822", 1)]
SW[-1] = ("Night", NIGHT, 1)
page('<p class="lead">The application sits inside a tropical sunset. A pastel sky and palm silhouettes stay behind the content, dark glass panels carry the text, and neon marks what matters now.</p>'
     '<figure>' + month() + '<figcaption>Drawn design of the month view, filled with the demo data. Chips take the colour of the category, the bar on their left the colour of the calendar. Below 768 px the grid becomes an agenda list.</figcaption></figure>'
     '<div class="sw">' + "".join(f'<div style="background:{c};{"color:#F7F1FF;border:1px solid rgba(255,255,255,.4)" if l else ""}">{n}<br>{c}</div>' for n, c, l in SW) + '</div>'
     '<div class="two" style="grid-template-columns:1fr 1fr 1fr"><div><span style="font:400 33px/1.2 Yellowtail;color:#FF94CC">Yellowtail</span><br><span class="muted">Brand and page titles</span></div><div><span style="font:400 27px/1.45 Anton">Anton</span><br><span class="muted">Calendar headings, buttons</span></div><div><span style="font:600 25px/1.56 Inter">Inter</span><br><span class="muted">Body text, forms and tables</span></div></div>',
     opener="Interface design", small="Visual language and the month view")


# ------------------------------------------------------------------ 7 admin + validation
page('<p class="lead">The Admin Area covers every kind of data in the application, including editing. It is also where the strictest rules apply.</p>'
     '<h2>Admin Area</h2>' + table(["Section", "Role", "What it offers"], [["Dashboard", "Admin, Manager", "Counts, upcoming events and the latest events"], ["Calendars, Events, Categories", "Admin, Manager", "List with search and paging of 15, detail, create, edit, delete"], ["Shares, Invitations, Notifications", "Admin, Manager", "The same. People are entered by e-mail"], ["Users", "Admin only", "Edit e-mail, name and roles. Create and delete accounts"]], ["34%", "20%", "46%"], "pinkhead")
     + '<p>No user ViewModel contains a password hash, and no form can change an existing password. An initial password is accepted only when an account is created.</p>'
     '<h2>Validation in three places</h2>' + table(["Where", "How", "Example"], [["Browser", "jQuery Unobtrusive Validation", "An end before the start is flagged while the form is being filled in"], ["Controller", "Data annotations and <code>ModelState</code>", "<code>[Required]</code>, <code>[StringLength]</code>, <code>[EmailAddress]</code>, <code>[Compare]</code>"], ["Service", "Business rules", "A calendar cannot be shared with its owner or twice with one person"]], ["16%", "34%", "50%"])
     + '<h2>Our own attribute: DateAfter</h2><p><code>DateAfterAttribute</code> requires a date to be later than another property. It guards the end of an event and the end of its repetition, and the same rule runs in the browser through an adapter and <code>dateafter.js</code>.</p>'
     '<p style="background:#261845;border-left:3px solid #FFD166;padding:10px 14px;border-radius:0 8px 8px 0"><code>[DateAfter(nameof(StartDate))]<br>public DateTime EndDate { get; set; }</code></p>'
     '<h2>Accounts and files</h2><div class="two"><ul><li>Registration and sign-in use ASP.NET Core Identity with cookies.</li><li>Passwords need at least 8 characters with an upper-case and a lower-case letter, a digit and a symbol.</li></ul><ul><li>Profile images are JPG, PNG or GIF up to 2 MB, and the content must match the extension.</li><li>File storage refuses any path outside the web root.</li></ul></div>',
     opener="Administration and validation", small="Admin Area, input checks, accounts and files")

# ------------------------------------------------------------------ 8 quality
page('<p class="lead">The design is meant to be provable. Controllers are tested through the real application services, down to a real SQL Server database.</p>'
     '<h2>Testing</h2><ul><li>xUnit tests are organised by layer: domain, application, infrastructure, services, controllers and web.</li><li>Each database test gets its own temporary SQL Server database, dropped when it ends. Only the user directory is replaced by a test double.</li><li>Controller tests cover calendars, events, shares, invitations, notifications, the profile and the Admin Area.</li><li>GitHub Actions restores, builds in Release and runs the tests on every push and pull request to <code>main</code>.</li></ul>'
     '<h2>Logging</h2><p>Serilog writes to the console and to a daily rolling file. Requests are logged, and controllers record creates, updates, deletes and failures through <code>ILogger&lt;T&gt;</code>.</p>'
     '<h2>Technology</h2>' + table(["Part", "Technology"], [["Framework", "ASP.NET Core 10 MVC, .NET 10"], ["Data access", "Entity Framework Core 10, Code-First with migrations"], ["Database", "SQL Server"], ["Accounts", "ASP.NET Core Identity"], ["Interface", "Razor views, Bootstrap 5, jQuery Unobtrusive Validation, own theme"], ["Logging", "Serilog"], ["Tests", "xUnit"]], ["28%", "72%"], "orangehead")
     + '<h2>Demo accounts</h2><p>Seeded at startup for development and the defence, together with calendars, events, a pending share and a pending invitation.</p>' + table(["Role", "E-mail", "Password"], [["Admin", "admin@calendar.app", "Admin123!"], ["Manager", "manager@calendar.app", "Manager123!"], ["User", "user@calendar.app", "User123!"]], ["28%", "42%", "30%"], "yellowhead"),
     opener="Quality and technology", small="Testing, logging, technology stack and demo accounts")

page('<p class="lead">Every point of the assignment and the part of the design that answers it.</p>' + table(["", "Requirement", "Answer in the design"], [[f'<span class="num" style="font-size:15px">{a}</span>', b, c] for a, b, c in [
    ("1", "Design document", "This document"), ("2", "ASP.NET Core MVC 10 or newer", "All projects target <code>net10.0</code>"), ("3", "MVC, layers, OOP, no SQL", "LINQ over EF Core only"),
    ("4", "Four layers", "Web, Application, Domain, Infrastructure"), ("5", "Functionality through services", "Service interfaces in Application"), ("6", "Presentation without Infrastructure", "Only <code>Program.cs</code>, for dependency injection"),
    ("7", "Controllers without lower-layer logic", "They call services and translate <code>ServiceResult</code>"), ("8", "Code-First with migrations", "<code>InitialCreate</code> on SQL Server"), ("9", "Repository pattern", "Interfaces in Domain, classes in Infrastructure"),
    ("10", "Five own entities and a foreign key", "Six entities, four lookup entities, ViewModels and DTOs"), ("11", "Admin Area with editing", "All data, without access to password hashes"), ("12", "Server validation and own attribute", "Annotations, service rules, <code>DateAfterAttribute</code>"),
    ("13", "Identity and roles", "Admin, Manager and User"), ("14", "Responsive interface", "Bootstrap 5 with the sunset theme"), ("15", "Sufficient coverage of the topic", "Requirements F1 to F10"),
    ("B1", "Bonus: image upload", "Profile image with a content check"), ("B2", "Bonus: controller tests", "Through real services and a test database"), ("B3", "Bonus: logging", "Serilog used in controllers"), ("B4", "Bonus: Unit of Work", "Generic <code>UnitOfWork&lt;TContext&gt;</code>")]], ["8%", "41%", "51%"], "pinkhead"),
     opener="Assignment coverage", small="Each requirement and where it is met")


# ------------------------------------------------------------------ assemble
def contents():
    rows = "".join(f'<a href="#p{p}"><span class="n">{i}</span><span class="tt">{ti}<small>{s}</small></span><span class="pg">{p}</span></a>' for i, (ti, s, p) in enumerate(toc, 1))
    return ('<h1 class="plain" style="font-size:58px;margin-bottom:22px">Contents</h1><div class="toc">' + rows + '</div>'
            '<h2 style="margin-top:34px">Where to find what the assignment asks for</h2>' + table(["Assignment", "Chapter"], [["Funkční požadavky", f"1 Functional requirements, page {toc[0][2]}"], ["Návrh entit a diagram tříd", f"3 Class design, page {toc[2][2]}"], ["Návrh databáze", f"4 Database design, page {toc[3][2]}"]], ["40%", "60%"], "pinkhead"))


total = len(pages) + 2


def frame(n, inner, cls="", top=""):
    y = 60 + (n - 2) / (total - 2) * 960
    return f'<section class="page {cls}" id="p{n}">{top}<div class="body">{inner}</div><div class="edge"><i style="top:{y:.0f}px">{n}</i></div></section>'


out, chapter = [cover(), frame(2, contents())], 0
for n, (opener, title, html) in enumerate(pages, 3):
    if opener:
        chapter += 1
        out.append(frame(n, html, "opener", band(opener, chapter)))
    else:
        out.append(frame(n, html))
CHECK = """<script>document.fonts.ready.then(()=>{const bad=[];document.querySelectorAll('.body').forEach(b=>{
const end=Math.max(...[...b.children].map(c=>c.getBoundingClientRect().bottom))-b.getBoundingClientRect().top;
bad.push(b.parentNode.id+':'+Math.round(end)+'/'+b.clientHeight+(end>b.clientHeight?' OVERFLOW':''))});document.body.dataset.fit=bad.join(', ')})</script>"""
doc = (f'<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Vice City Calendar: design document</title><meta name="author" content="Samuel Kouřil, Adam S. Štefánik">'
       f'<link rel="stylesheet" href="style.css"></head><body>{DEFS}{"".join(out)}')
(HERE / "index.html").write_text(doc + "</body></html>")

if __name__ == "__main__":
    tmp = HERE / ".check.html"
    tmp.write_text(doc + CHECK + "</body></html>")
    base = [CHROME, "--headless", "--disable-gpu", "--virtual-time-budget=8000"]
    dom = subprocess.run(base + ["--dump-dom", tmp.as_uri()], capture_output=True, text=True).stdout
    tmp.unlink()
    print(re.search(r'data-fit="([^"]*)"', dom).group(1).replace(", ", "\n"))
    subprocess.run(base + ["--no-pdf-header-footer", "--generate-pdf-document-outline", f"--print-to-pdf={PDF}", (HERE / "index.html").as_uri()], check=True, capture_output=True)
    print(PDF, PDF.stat().st_size // 1024, "kB")
