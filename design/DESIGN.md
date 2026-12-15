# Vice City Calendar: frontend design spec ("Vice City at golden hour")

Mood reference: `design/wallpaperflare.com_wallpaper.jpg`, a pastel sunset sky (blue → lavender → pink → peach) with plum palm silhouettes and seagulls. Nothing in the UI is implemented yet; this is the target. When building any view, follow this file. `CLAUDE.md` holds the short version.

## 1. Concept

The app sits *in* a tropical sunset: a fixed pastel sky with palm silhouettes behind everything. All content lives on **dark glass panels** floating over it, and **neon signage** (pink, cyan) marks the brand, headings, primary actions and *today*. The look is an 80s-Miami / retro-neon feel in the spirit of the GTA Vice City games, inspired by the aesthetic but never copied:

- No Rockstar/GTA logos, characters, screenshots or game assets. The app name "Vice City Calendar" and GTA-flavoured demo content are allowed (owner's decision).
- The wallpaper is a **mood reference only** (fan wallpaper of unknown origin). It never ships in `wwwroot`; the in-app scenery is our own CSS gradient + SVG.

## 2. Color tokens

Defined as CSS custom properties in `wwwroot/css/vicecity.css` (`:root`). Views and other CSS use the tokens, never hard-coded colors (except user data: `Calendar.Color`, `Category.Color`).

| Token | Value | Use |
|-------|-------|-----|
| `--vc-sky-top` | `#6E86B4` | Sky gradient, top |
| `--vc-sky-lavender` | `#9A7DAE` | Sky gradient |
| `--vc-sky-pink` | `#C47FB0` | Sky gradient |
| `--vc-sky-peach` | `#F4A98A` | Sky gradient, horizon; weekend tint |
| `--vc-palm` | `#6E3560` | Near palm silhouettes |
| `--vc-palm-far` | `#8C5A8E` | Far palms, seagulls |
| `--vc-night` | `#1A1033` | Solid dark surface, inputs |
| `--vc-glass` | `rgba(26,16,51,.72)` | Panels (with `backdrop-filter: blur(12px)`) |
| `--vc-glass-border` | `rgba(255,255,255,.12)` | Panel and cell borders |
| `--vc-neon-pink` | `#FF3EA5` | Brand, primary, danger, unread |
| `--vc-neon-pink-text` | `#FF94CC` | Small pink text (validation, danger outline): 4.9:1 on glass, `--vc-neon-pink` itself is only 3:1 |
| `--vc-neon-cyan` | `#2DE2E6` | Today, focus ring, success, secondary |
| `--vc-neon-orange` | `#FF8A3D` | Gradient end, warning, "now" line |
| `--vc-neon-yellow` | `#FFD166` | Rare highlights (badges, stars) |
| `--vc-text` | `#F7F1FF` | Body text on glass |
| `--vc-text-muted` | `#C9B8E0` | Secondary text, dimmed days |

- **Semantic mapping**: success = cyan, danger = pink, warning = orange, info = cyan. Override Bootstrap's `--bs-*` CSS variables (`--bs-body-color`, `--bs-body-bg`, `--bs-primary-rgb`, `--bs-link-color`, `--bs-border-color`, …) with these tokens rather than rewriting Bootstrap classes.
- **Glow recipe**: `text-shadow: 0 0 4px currentColor, 0 0 12px <neon>, 0 0 24px <neon>;` (boxes: same values as `box-shadow`). Only on brand, page headings, today and hovered primary actions, never on body text.
- **Primary gradient**: `linear-gradient(90deg, var(--vc-neon-pink), var(--vc-neon-orange))`.

## 3. Typography

All fonts are free (SIL Open Font License), downloaded from Google Fonts and **self-hosted** in `wwwroot/fonts/` as `.woff2` with their `OFL.txt`, loaded via `@font-face` with `font-display: swap`. No runtime calls to Google.

| Role | Font | Style |
|------|------|-------|
| Brand, page titles | **Yellowtail** (fallback **Mr Dafoe**) | Neon script, pink + glow, only at ≥ 1.5rem |
| Calendar headings, month name, weekday labels, nav links, buttons, table headers | **Anton** (alt. **Bebas Neue**) | Uppercase, `letter-spacing: .06em` |
| Body, forms, tables, event titles | **Inter** (fallback system-ui stack) | Regular/semibold |

Scale: brand 2.25rem · h1 2.5rem · h2 1.75rem · h3 1.25rem · body 1rem · small .875rem.

## 4. Background and scenery

- `body` gets a fixed full-viewport sky: `linear-gradient(180deg, --vc-sky-top 0%, --vc-sky-lavender 40%, --vc-sky-pink 70%, --vc-sky-peach 100%)` with `background-attachment: fixed`.
- Our own simple SVG palm silhouettes `wwwroot/img/palm-left.svg` and `palm-right.svg` (fill `--vc-palm`, a smaller back palm in `--vc-palm-far`), plus `seagulls.svg`. Pinned bottom-left / bottom-right, `position: fixed; z-index: 0; pointer-events: none;` and `aria-hidden="true"`. Content sits above at `z-index: 1`.
- Below `md`: palms scaled to ~40 % or hidden; seagulls hidden.
- Optional: a very faint horizontal "sun stripes"/scanline overlay (`repeating-linear-gradient`, opacity ≤ .05) near the horizon.

## 5. Components

### Navbar
Dark glass bar, sticky top. Brand "CalendarApp" in Yellowtail, pink with the glow. Links in Anton, uppercase, `--vc-text-muted`; the active link turns `--vc-text` with a 2px pink underline glow. Right side: notification bell (Bootstrap Icons `bi-bell`) with a pink pill badge for the unread count, then the avatar (32px circle, cyan 2px ring) with a glass dropdown (Profile, Admin if in role, Logout).

### Buttons
- Primary: primary gradient, dark `--vc-night` Anton text (white fails 4.5:1 on the pink-orange gradient), pill radius; on hover a pink box glow and slight lift (`translateY(-1px)`).
- Secondary: transparent, 1px cyan border, cyan text; hover fills with `rgba(45,226,230,.12)`.
- Danger: solid pink. Link buttons: cyan text.

### Cards and panels
`--vc-glass` background, `backdrop-filter: blur(12px)`, 1px `--vc-glass-border`, radius 1rem, shadow `0 8px 32px rgba(0,0,0,.35)`. Card titles in Anton.

### Forms
Inputs and selects: `--vc-night` background, `--vc-text` text, `--vc-glass-border` border, radius .5rem. Focus: border cyan + `box-shadow: 0 0 0 .2rem rgba(45,226,230,.35)` (replaces the template's blue `#258cfb` focus in `site.css`). Labels in `--vc-text-muted`. Validation messages and invalid borders in pink. Color pickers (calendar/category color) show a swatch preview.

### Calendar month view (centerpiece)
- Header: month + year in large Anton with the pink glow, neon chevron prev/next buttons, "Today" secondary button, view switcher (Month / Week / Day) as a segmented control with the active segment in the primary gradient.
- Weekday row: Anton, small, cyan, uppercase (Mon–Sun; week starts Monday).
- 7-column CSS grid of glass cells, min-height ~110px, 1px glass borders. Day number top-right in Anton.
- **Today**: cyan neon border + glow, day number in a cyan circle, slow pulse.
- Weekends: faint peach tint (`rgba(244,169,138,.08)`). Days outside the month: `--vc-text-muted` at 50 % opacity.
- **Event chips**: background = `Category.Color` (fallback `Calendar.Color`), white text, 3px left bar in the calendar's color, `Category.Icon` (Bootstrap Icons class) before the title, time prefix for non-all-day events, ellipsis on overflow. Max 3 chips per cell, then "+N more" link opening the day.
- Recurring events show a small `bi-arrow-repeat` icon.
- Clicking an empty cell opens Create Event for that date.

### Week and day views
Time column on the left in Anton (`--vc-text-muted`), hour lines in glass border color, event blocks positioned by time with the chip styling, all-day row on top, and a neon orange "now" line with a dot on today's column.

### Calendar list / filters
Sidebar (or top strip on mobile) listing the user's calendars and calendars shared with them: color dot from `Calendar.Color`, name, a share icon for shared ones; each toggles visibility in the grid.

### Event detail / forms
Glass card; title in Anton; category badge in its color; date range with `bi-clock`, location with `bi-geo-alt`; invitees list with status pills (Pending = yellow outline, Accepted = cyan, Declined = pink).

### Notifications
Bell dropdown: glass list of the latest ~5, unread items with a pink dot and slightly brighter background, relative time in muted text, "Mark all as read" and "See all" footer links. Full page: same list styling with paging.

### Invitations and sharing
Invitation card: event summary + inviter; Accept = cyan button, Decline = pink outline. Share dialog: Bootstrap modal in glass, user email input, access level as segmented control.

### Admin Area
Same theme, denser: glass tables (`table` with transparent background, `--vc-text`), Anton uppercase headers in cyan, striped rows `rgba(255,255,255,.03)`, row hover `rgba(255,62,165,.08)`, action icons (edit cyan, delete pink). Search bar and neon pagination (active page in the primary gradient). Dashboard: stat tiles as glass cards with big Anton numbers in neon colors. It should feel like an in-game menu but stay functional and readable.

### Login / Register
No container chrome: full sunset scene, brand in large Yellowtail (~3.5rem) with glow above a centered glass card (max-width ~420px). Primary submit full width.

### Empty states and errors
Short message in muted text plus a small palm/sunset SVG; one primary call to action ("Create your first calendar"). Error page: big Anton "404"/"Error" with pink glow.

### Footer
Thin glass strip, muted text, centered.

## 6. Motion

- Brand neon flicker once on page load (~1s keyframes on opacity/text-shadow).
- Hover: glow intensifies over 150ms; buttons lift 1px.
- Today cell: slow glow pulse (3s, infinite, subtle).
- Dropdowns/modals: Bootstrap fades only.
- Everything above disabled under `@media (prefers-reduced-motion: reduce)`.

## 7. Accessibility

- Body text always sits on dark glass or `--vc-night`, never directly on the pastel sky. Contrast ≥ 4.5:1 for text (`--vc-text` on `--vc-glass` over the sky passes).
- Neon colors only for large text, borders, icons and decoration. Small text in neon must be checked for contrast.
- Event chips: user-chosen category colors can be light, so compute text color (white or `--vc-night`) from the background's luminance.
- Focus always visible (cyan ring); don't remove outlines.
- Information never by color alone: chips show title + icon, statuses show text.
- Decorative SVGs `aria-hidden="true"`.

## 8. Responsive

- Bootstrap 5 breakpoints, mobile-first.
- `< md`: month grid becomes an **agenda list** grouped by day (day header in Anton, chips stacked full width); week view becomes day view; calendar sidebar becomes a collapsible top strip; navbar collapses into an offcanvas glass menu; palms shrink or hide.
- `md`–`lg`: month grid with max 2 chips per cell.
- Tables in the Admin Area wrap in `.table-responsive`.

## 9. Implementation approach

- No build step (no Sass/npm). Plain CSS.
- New `wwwroot/css/vicecity.css`: `@font-face`, tokens, Bootstrap variable overrides, base, scenery, components, calendar, motion, reduced-motion. Loaded in `_Layout.cshtml` after `bootstrap.min.css` and before `site.css`.
- Clean out the template's blue/white rules in `site.css` and `Views/Shared/_Layout.cshtml.css` (navbar `bg-white`, `navbar-light`, `text-dark` classes in `_Layout.cshtml`).
- Add Bootstrap Icons to `wwwroot/lib/bootstrap-icons/` (local copy, like Bootstrap and jQuery).
- Fonts in `wwwroot/fonts/`, SVGs in `wwwroot/img/`.
- Calendar grid is server-rendered Razor (a partial or ViewComponent fed by a ViewModel from the Application layer) with small vanilla JS in `site.js` for view switching and the "+N more" popover. No external calendar library.
- Admin Area layout (`Areas/Admin/Views/_ViewStart.cshtml`) reuses the same `_Layout` or a variant with a sidebar, same CSS.
