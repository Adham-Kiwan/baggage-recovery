# SkyBook session log (newest first)

## 2026-11-21 · M2 Core CRUD (SB-01 … SB-07, + SH-11) · done
- **Branch:** `feature/skybook-m2` (SH-11 also on its own `shared/sh-11-demo-data` branch/PR, merged into this one).
- **Changed:**
  - Domain + data: `Models/Entities/{Flight,Booking,BookingStatus,CheckedBag}.cs`, `Data/Configurations/*` (Fluent config,
    `UtcDateTimeConverter`), `Data/IUnitOfWork.cs`, migration `AddFlightsAndBookings`, `Data/Seed/DemoDataSeeder.cs`, `DbInitializer`.
  - Layers: `Repositories/{Flight,Booking}Repository`, `Services/{Flight,Booking}Service`, `Services/BookingRules.cs`, `ServiceResult`.
  - Identity: `Areas/Identity/Pages/Account/Register` + `Manage/Index` (FullName + phone), `Services/Identity/AppClaimsPrincipalFactory`.
  - UI: new `_Layout` (brand, role-aware nav, footer), landing page, `SearchController`, `TripsController` (My Trips, details,
    book, cancel, bag check-in), `FlightsController` (admin CRUD), placeholder `LostBagsController`.
  - Validation: `Validation/{DateAfter,NotEqualTo}Attribute.cs` + `wwwroot/js/validation-adapters.js`.
  - Config: `Seed:DemoPassengerEmail/Password` (local test values in `appsettings.Development.json`).
- **How to test:**
  1. `docker compose up -d sqlserver rabbitmq` → `dotnet run --project src/SkyBook/SkyBook.Web` (seed runs on startup).
  2. Anonymous: search `/Search?Origin=BEY` (SB109 has only 4 seats). Register a new account → navbar shows your name, nav shows My Trips/Lost Bags.
  3. Book a flight → trip page → check in 1–3 bags → tag `SB` + 6 digits; try a 4th → refused; Cancel is now hidden (bags).
  4. Log in as `admin@skybook.local` → Flights (create/edit/delete, try invalid input) → Diagnostics shows `BagCheckedIn` Published.
  5. RabbitMQ UI → Queues → `bagtrace.inbox` (stop BagTrace first) shows the `BagCheckedIn` messages.
  6. Demo passenger: `passenger@skybook.local` (password in `appsettings.Development.json`) → My Trips → `SKB-DEMO01` with tags SB100001/2.

### Verification (milestone test, 2026-11-21, local run + Docker)
| Task | Criterion | How verified | Result |
|---|---|---|---|
| SB-01 | Entities + enums in `Models/Entities` | Code review | ✅ |
| SB-01 | Fluent config: lengths, unique TagNumber, unique number+departure | Migration file (unique + filtered indexes, check constraints); duplicate create rejected in UI | ✅ |
| SB-01 | Repos + services registered in DI | App runs; all pages resolve services | ✅ |
| SB-01 | `AddFlightsAndBookings` applies cleanly | `dotnet ef database update` + app startup + fresh container start | ✅ |
| SB-02 | Register page with FullName + Phone required | Invalid submit: client errors, **no POST sent** (network log); valid submit creates account | ✅ |
| SB-02 | New users get `Passenger` automatically | SQL: AspNetUserRoles shows both new accounts as Passenger | ✅ |
| SB-02 | Navbar shows FullName | Navbar after register; Manage → change name → navbar updates immediately | ✅ |
| SB-03 | Branded navbar/footer, landing search form | Screenshots desktop + 375px | ✅ |
| SB-03 | Role-aware nav | Anonymous: Search only · Passenger: My Trips, Lost Bags · Admin: Flights, Diagnostics; Passenger → `/Flights`, `/Diagnostics` = AccessDenied | ✅ |
| SB-03 | Responsive at phone width | 375px: landing, nav (hamburger), search, My Trips, trip details, admin Flights/Edit; no page-level horizontal scroll | ✅ (after fix) |
| SB-04 | Admin-only CRUD | List/create/edit/delete in the UI as admin; passenger gets AccessDenied | ✅ |
| SB-04 | Client validation (arrival > departure, capacity > 0, IATA, origin ≠ destination, flight no.) | jQuery Validate error list in the browser shows all 4 custom/regex/range errors | ✅ |
| SB-04 | Server validation | Same invalid POST sent with client validation bypassed → same 4 errors; POST without antiforgery token → 400 | ✅ |
| SB-04 | Can't delete a flight with bookings | Delete SB109 → "can't be deleted because it has bookings"; delete empty SB201 → deleted | ✅ |
| SB-05 | Search by route/date with seats left | `Origin=BEY` → 4 flights; `BEY→FRA` + date → 1; invalid codes → field errors | ✅ |
| SB-05 | Capacity enforced | SB109 filled → "Full", Book disabled; direct POST → "Sorry, flight SB109 is full." | ✅ |
| SB-05 | No double booking | Search shows "Booked"; direct POST → "You already have a booking on flight SB109." | ✅ |
| SB-05 | My Trips lists only my bookings | My Trips (upcoming/past split); other user's booking id → 404 | ✅ |
| SB-05 | Cancel before departure | Cancel → Cancelled; cancel again / flown flight / booking with bags → friendly refusal; re-book after cancel works | ✅ |
| SB-06 | Add 1–3 bags (type, colour, weight, description) | 3 bags added (UI + POST); 4th → "at most 3 bags"; weight 50 / colour "Plaid" → errors (client + server) | ✅ |
| SB-06 | Unique tag `SB` + 6 digits | Tags SB251346, SB954712, SB984452; unique index in DB | ✅ |
| SB-06 | `BagCheckedIn` via outbox, Published on Diagnostics | Diagnostics: Published `bag.checkedin`; MessageLogs = 5 Published; payload inspected in `bagtrace.inbox` (UTC `Z` dates) | ✅ |
| SB-07 | ~10 flights, demo passenger, booking, bag per `docs/demo-data.md` | Seed log + login as demo passenger → SKB-DEMO01 on SB101 with SB100001/SB100002 | ✅ |
| SB-07 | Development only, idempotent | Seeder gated by `IsDevelopment()`; restart → still 10 flights, 2 seed bags, 1 demo booking, 2 outbox rows | ✅ |
| All | `docker compose up --build -d` smoke test | `/health` Healthy (db + rabbitmq), landing/search 200, demo passenger login → trip page | ✅ |

**Not verified:** BagTrace consuming `BagCheckedIn` (BT-06 isn't built yet). The current BagTrace container dead-lettered the 5 messages
("No handler registered"), which is the expected poison-message behavior.

**Bugs found and fixed during the test:** (1) a rule error on bag check-in was invisible when the form was hidden (summary moved
outside the form); (2) the HTML `min` attribute overrode the `[Range]` message; (3) the admin flights table widened the page at 375px.

### Defense notes
- **SB-01**
  - Layers: Controller → Service (rules) → Repository (EF queries) → DbContext. `IUnitOfWork.SaveChangesAsync` commits the business
    rows and the outbox rows together, so services never touch the DbContext directly.
  - Business rules are enforced twice: in the service (friendly message) and in the DB (unique/filtered indexes, check constraints)
    as a safety net against races. The filtered index `[Status]='Confirmed'` lets a passenger re-book after cancelling.
  - `CheckedBag.Id` is a Guid we generate, and it's the same value as `BagCheckedIn.BagId`, so both apps can name the same bag without sharing a DB.
  - A value converter marks DateTimes read from SQL as UTC, so messages serialize with `Z`.
- **SB-02**
  - Identity UI pages are overridden by putting a page at the same path in `Areas/Identity`. Register adds the `Passenger` role, so admins only come from the seeder.
  - FullName lives in the auth cookie as a claim (custom `UserClaimsPrincipalFactory`), so there's no DB query per page.
    After a profile edit, `RefreshSignInAsync` re-issues the cookie.
- **SB-03**
  - Role-aware nav is only cosmetic. Real protection is `[Authorize(Roles=…)]` on the controllers (passenger → `/Flights` = AccessDenied).
  - The search uses GET, so results can be bookmarked. One partial (`_FlightSearchForm`) is reused on the landing and search pages.
- **SB-04**
  - Custom validation attributes implement `IClientModelValidator`: the server emits `data-val-*` attributes, and a small JS adapter
    registers the same rule with jQuery Validate. One rule, two enforcement points.
  - Client validation is for UX and is bypassable; the server re-checks everything (verified by POSTing invalid data directly). POSTs require the antiforgery token.
  - Delete is refused when bookings exist (history must be kept); the FK is also `Restrict`.
- **SB-05**
  - Capacity check + insert run in a **SERIALIZABLE** transaction: SQL Server's range locks stop two passengers from both taking
    the last seat. The loser gets a friendly "try again" (deadlock 1205 / unique index caught).
  - Ownership: every service method takes `userId` and the query filters on it, so another user's booking id gives a 404, not a 403 leak.
  - `BookingRules` is pure, shared by the page (which buttons to show) and the service (enforcement), so they can't disagree.
- **SB-06**
  - Transactional outbox: `outbox.Add(BagCheckedIn)` + `SaveChanges` stores the bag and the message atomically; the background
    publisher sends it with confirms. If RabbitMQ is down, the message simply waits.
  - Colours come from a fixed list because BagTrace's matching compares them: free text would break matching.
  - Tags are random (not guessable), with uniqueness checked plus a unique index; 100000–199999 is reserved for seed data.
- **SB-07**
  - The seeder is idempotent by business key (flight number, email, booking ref, tag), not by "is the table empty", so partial seeds heal themselves.
  - Seeded bags publish `BagCheckedIn` like real check-ins: each app owns only its DB, and BagTrace learns about the demo bags through the real message flow.

### Design decisions (for the next SH PR / DECISIONS.md)
- Times are entered, stored and shown in **UTC** (labelled in the UI), matching the contract's `DepartureUtc`.
- A booking **can't be cancelled once bags are checked in**, so BagTrace's manifest never contains bags of cancelled trips
  (there is no "bag removed" message in the contract).
- Seats are auto-assigned (first free seat, rows of A–F); no seat picker.
- SH-11 (demo data) became D-011 in `docs/DECISIONS.md`.

### Next / open issues
- **IC-1 is not runnable yet** (needs SB-09/11/12/13 + BT-06…09). Next SkyBook task: **SB-08**.
- The 5 `BagCheckedIn` messages from this test (incl. the seeded SB100001/2) are in `bagtrace.inbox.dlq`, because BagTrace has no handler yet.
  Once BT-06 is done, move them back to `bagtrace.inbox` (RabbitMQ UI → `bagtrace.inbox.dlq` → *Move messages*), or reset the volumes
  (`docker compose down -v`) so the seeder republishes. Tell Hassan.
- New task **SB-23**: EF warns "savepoints disabled because MARS is enabled" on explicit transactions. Harmless, but review MARS.
- `.claude/launch.json` (local preview config) is not committed.

