# Project Log

## Milestones

| # | Milestone | Status |
|---|---|---|
| 1 | Project structure and environment verification |  Complete |
| 2 | Requirements and system design |  Completed |
| 3 | Business Central development | Completed |
| 4 | .NET foundation | Complete |
| 5 | Student registration interface | Completed |
| 6 | Business Central integration | completeds |
| 7 | Testing and refinement | Not started |
| 8 | Documentation and future expansion | Not started |

## Milestone 1 Complete

- [x] Existing AL project confirmed in `AL/`
- [x] .NET SDK 10.0.404 verified
- [x] `docs/` and `DOTNET/` folders created
- [x] `.gitignore` created, Git repository initialised
- [ x ] First commit
- [ x ] AL project compiles and publishes to BC260
- [ x ] .NET project created in `DOTNET/LUC.StudentPortal`

## Decisions

- One parent repository, with separate AL and .NET projects.
- The portal integrates with Business Central through its API only.
- Target framework: .NET 10.

## Open issues / assumptions to verify

- Authentication method for on-premises API calls (Windows auth in use locally).
- Actual API port and whether OData services are enabled.
- Leftover `Default Publisher_...app` build file in `AL/` (ignored by Git).

## Milestone 2 decisions

- Open sign-up; optional admission reference stored, not enforced.
- BC assigns the student number (number series). New BC records start as Pending Verification.
- Idempotency: portal-generated Submission ID (GUID), checked before create, unique key in BC.
- BC owns the programme list (LUC Programme table + read-only API); intake and study mode are enums.
- Single .NET project with folder boundaries (Controllers / Services / Integration / Data).
- Save the submission first, then call BC; background worker retries with backoff.
- BC API: publisher luc, group registration, version v1.0, entity set students.
- Authentication method for BC calls to be decided in Milestone 6 after testing the real server.

## Open issues

- Confirm the BC API port and whether OData services are enabled (Milestone 3).
- Choose the BC authentication method (Milestone 6).
- Confirm Data Protection Act treatment of the Gender field if the project goes beyond learning.
- Country/Region list in the Lakeside company is not empty: Kenya exists with code KEN (three-letter ISO codes). Use three-letter codes for any countries added later. Add more countries before Milestone 5.

## Milestone 3 design refinements

- Correction to Milestone 2: duplicate prevention in BC is enforced in AL code (OnValidate/OnInsert),
  not with unique keys, because unique keys cannot ignore empty values (staff-created students have
  no portal Submission ID and card pages insert before fields are filled).
- Added enums 50112 "LUC Gender" and 50113 "LUC ID Document Type"; ID document type + number identify a person.
- Date of birth range in BC is 16 to 80 years.
- Working company for the project: "Lakeside University College" (id 511c5f36-00e7-f111-8af0-e86a64f8f1c5). CRONUS is untouched.
## Milestone 3 progress (Step 4)

- Added table 50105 "LUC Programme", page 50114 "LUC Programme List" (new ID: the plan lacked a maintenance page).
- Added table 50110 "LUC Student Setup" (singleton) and page 50111 "LUC Student Setup" holding the number series.
- Number series LUCSTUD (LUC-000001 to LUC-999999) configured in the Lakeside company.
- "Open for Registration" defaults to false: new programmes are hidden from the portal until staff open them.
- Department and Faculty are plain text on LUC Programme for now (proper tables belong to the academic-programmes module).

## Milestone 3 progress (Step 5)

- LUC Student table completed: academic fields (20-29), status and system fields (30-32).
- Department, Faculty and Programme Name are FlowFields from LUC Programme (derived, never typed).
- BC system fields used instead of custom ones: SystemId (the API "id", the portal's BC reference), SystemCreatedAt, SystemModifiedAt.
- Student number assigned in OnInsert from the LUCSTUD series.
- Setting Status to Active requires the essential fields and stamps Admission Date if empty.
- Active students cannot be deleted.
- Programme "open for registration" is enforced by the portal dropdown. BC does not block staff from assigning a closed programme.

## Milestone 3: object ID clash with libManagement

- Publishing failed: pages 50101 and 50102 were also defined by the libManagement extension (D:\LIBRARY_MANAGEMENT\library\libManagement), which declares the same ID range 50100-50149.
- Fix: renumbered LUC Student List to 50115 and LUC Student Card to 50116. Tables were untouched (they hold data). Range in app.json unchanged.
- The two projects still share a range. Before adding any new object, run the ID clash check (compare object type + ID across both projects).
- Object plan update: pages 50101/50102 belong to libManagement. LUC pages: 50111, 50114, 50115, 50116.


Milestone 3 progress (Step 7)

- Added API pages 50103 "LUC Student API" and 50106 "LUC Programme API" (publisher luc, group registration, version v1.0). Both served on port 7048.
- Student API: create and read only (no modify, no delete). studentNumber, status, admissionDate, yearOfStudy and derived fields are read-only.
- Idempotency check for the portal: GET students?$filter=portalSubmissionId eq <guid>.
- Programme API is fully read-only. Portal dropdown query: programmes?$filter=openForRegistration eq true.
- Verified from PowerShell: programme list, create, lookup by submission ID, duplicate submission rejected, duplicate identity rejected, invalid academic year rejected, status cannot be forced to Active.
- Codeunit 50104 not needed yet (logic lives in table triggers). ID stays reserved.


- BC license date filter only allows months 11, 12, 01, 02. Test dates (birth dates, admission dates) must fall in those months. After February, Today() will be rejected too, so activation (which stamps the admission date) will fail until the license or environment is changed.

Miilestone 4:
- Email confirmation is off (RequireConfirmedAccount = false) because there is no email sender yet. Enable it with the Notifications module.
## Milestone 4 progress (Steps 1-5)

- SQL Server instance localhost\BCDEMO verified: Windows login has dbcreator and sysadmin. The portal gets its own database, LUC_StudentPortal, separate from Business Central's database.
- Packages: dotnet add package picked 11.0.0 (targets net11.0) and failed with NU1202 on net10.0. Fix: pinned Microsoft.EntityFrameworkCore.SqlServer, Microsoft.AspNetCore.Identity.EntityFrameworkCore and Microsoft.EntityFrameworkCore.Design to the latest stable 10.0.x, and installed dotnet-ef at 10.0.x to match. Lesson: pin versions to the target framework.
- Added Data/ApplicationUser.cs (IdentityUser plus CreatedAtUtc) and Data/ApplicationDbContext.cs (IdentityDbContext of ApplicationUser). Personal registration data stays out of the account and will live in submissions (Milestone 5).
- Connection string DefaultConnection in appsettings.json uses Trusted_Connection (no password in the file).
- Program.cs: registered the DbContext and Identity with ApplicationUser and IdentityRole. Password: minimum 10 characters with a digit, upper-case and lower-case letter. Unique email. Lockout after 5 failed attempts for 15 minutes. Cookie paths /Account/Login and /Account/AccessDenied. app.UseAuthentication() runs before app.UseAuthorization().
- First migration InitialIdentity (20261127091533) created in Data/Migrations and applied. The database has 8 tables: the 7 Identity tables plus __EFMigrationsHistory. AspNetUsers includes CreatedAtUtc.
- dotnet run needs --project "DOTNET\LUC.StudentPortal" when run from the repository root.
- The app starts at http://localhost:5221.

## Open issues (additions)

- Email confirmation is off (RequireConfirmedAccount = false) because there is no email sender yet. Enable it with the Notifications module.
- HTTPS redirect warning at startup: the launch profile has no HTTPS port. Handle when preparing deployment.

- On Step 5,  i have done the following:
- Added view models RegisterViewModel and LoginViewModel with data annotations. Password strength rules stay in the Identity options in Program.cs (one source of truth).
- Added AccountController (Register, Login, Logout, AccessDenied) using UserManager and SignInManager through dependency injection.
- Security decisions: forms carry anti-forgery tokens; Logout is POST only; returnUrl is followed only if it is a local URL (open redirect protection); one generic message for failed logins; lockout enabled (5 failed attempts, 15 minutes); logs record the user ID, not the email address.
- Views: Account/Register, Account/Login, Account/AccessDenied. Added Shared/_LoginPartial to the navbar in _Layout.
- Manual test checklist: weak password rejected with Identity messages; mismatched passwords rejected; valid registration creates an AspNetUsers row with a hashed password (the plain password is stored nowhere); wrong password shows the generic message; five wrong attempts lock the account. Edit this list if any check behaved differently.
## Milestone 4 progress (Step 6)

- Roles: Student and Admin (constants in Data/AppRoles.cs). A Registry role was dropped: registry staff work in Business Central, so the portal has no use for it yet.
- Data/IdentitySeeder.cs creates the roles and, if configured, the first administrator. It is idempotent and runs at startup from Program.cs inside a manual service scope.
- The administrator email and password come from user secrets (SeedAdmin:Email, SeedAdmin:Password), stored outside the repository. For production, create the first administrator through a controlled one-off process.
- New registrations are added to the Student role before sign-in, so the login cookie carries the role. Role changes take effect at the next login.
- AdminController is protected with [Authorize(Roles = AppRoles.Admin)]. The Admin menu link is shown only to admins, but the attribute is the real protection.
- Accounts created before Step 6 have no role (the Step 5 test account).
- Manual tests: anonymous user is sent to login with a returnUrl; no-role and Student accounts get Access Denied on /Admin; the admin account opens it and returns there after login. Edit this line if any check behaved differently.

## Milestone 5 progress (Step 1)

- Plan: 1 submission table, 2 view model and lookups, 3 service and controller, 4 form page, 5 status page and history. Milestone 5 saves submissions only. Sending to Business Central is Milestone 6.
- Decisions: dropdown lists (programmes, countries) sit behind an IRegistrationLookups interface with a temporary fixed-list implementation; the BC-backed one arrives in Milestone 6. Academic year comes from configuration (Registration:AcademicYear). A required consent confirmation is stored with its timestamp. One submission per account (unique index on UserId); the filtered index from Milestone 2 is deferred until BC status syncs back. Enums are stored as text. Column lengths mirror the Business Central fields, so the registration email limit is 80 characters.
- Added Data/RegistrationEnums.cs (Gender, IdDocumentType, Intake, StudyMode match the BC enum names; SubmissionStatus is portal-only) and Data/RegistrationSubmission.cs.
- ApplicationDbContext: added DbSet, unique index on UserId, index on Status, foreign key to AspNetUsers with Restrict delete, string conversions for enums, BC-matching lengths. base.OnModelCreating stays first.
- Migration AddRegistrationSubmissions applied. RegisterViewModel email limit changed from 256 to 80.
- Open issue: an erase-my-data process is needed for the Data Protection Act (user deletion is restricted while a submission exists). ID number is stored in the portal database; consider column encryption and never log it.

## Milestone 5 progress (Step 2)

- Added Services/ folder: PhoneNumbers (normalises Kenyan mobiles to +254..., accepts other numbers only in international format), EnumOptions (dropdown items from enums, hiding NotSet, using [Display] text), IRegistrationLookups with LookupItem and a temporary StaticRegistrationLookups (programmes BSC-CS and BCOM; countries KEN, UGA, TZA, RWA), and RegistrationOptions.
- Registration:AcademicYear setting added to appsettings.json (2026/2027) and bound with the options pattern. IRegistrationLookups registered as scoped in Program.cs.
- Added Models/RegistrationFormViewModel. Email is not on the form (taken from the account). Simple rules use data annotations; cross-field rules (date of birth 16-80 years, ID number format by document type, phone format, enum choices, consent) are in Validate(). Cross-field rules may only appear after the simple rules pass.
- The existence of programme and country codes is checked in the service (Step 3), because that check is asynchronous and dropdown values can be forged.
- RegistrationEnums.cs: added [Display] names. The DocumentType property avoids the name IdDocumentType to keep the compiler unambiguous.
- Open issues: BC currently holds only country KEN (add the others before the real sync in Milestone 6). BC license date filter only allows months 11, 12, 01, 02, so test dates of birth must fall in those months when syncing.

## Milestone 5 progress (Step 3)

- Plan adjustment: Step 4 builds the form page and a basic status page (the form redirects to it); Step 5 adds registration history, the menu link and polish.
- Added Services/RegistrationResult (Success, Already, Failed factories), IRegistrationService and RegistrationService. SubmitAsync order: already submitted for this account, academic year configured, input sanity, programme and country codes against the lookups, duplicate identity document across accounts, then build and save the RegistrationSubmission (phone normalised, ID upper-cased, consent time, academic year from configuration, email from the account).
- The service takes the form view model as input (accepted shortcut; introduce a request class if a second front end appears). It logs the submission and user IDs only, never the ID number, phone or name.
- Double-click defence: a DbUpdateException is treated as already submitted if the account now has a submission (unique index on UserId is the final guard); otherwise it is rethrown.
- RegistrationFormViewModel gained display-only properties (Email, AcademicYear, SelectList lists) marked [BindNever, ValidateNever]. Added Models/RegistrationStatusViewModel, which excludes the ID number, phone and technical error text.
- Added RegistrationController ([Authorize(Roles = Student)]): Create (GET/POST, post-redirect-get with TempData) and Status. The user ID comes from the login cookie, never the form.
- Registered IRegistrationService in Program.cs.
- Open issue: add a unique index on (IdDocumentType, IdNumber) in the portal database if the duplicate-document check needs to be race-proof; Business Central is the final guard.

## Milestone 5 progress (Step 4)

- Added Views/Registration/Create.cshtml (personal details, contact, programme, consent; email shown read-only from the account) and Status.cshtml (status badge in student-friendly wording, details, TempData success banner). Status never shows the ID number, phone or technical errors.
- Added a My registration menu link for the Student role in Shared/_LoginPartial. It targets Status, which redirects to the form when there is no submission.
- Browser validation covers simple rules; cross-field rules (ID format by document type, phone, age range, enum choices, consent) and lookup checks run on the server only. Dropdown values are re-checked in the service because browsers can post any value.
- Manual tests: empty form, cross-field errors, valid submission with post-redirect-get, redirect back to status when already registered, duplicate identity document across accounts, Admin refused on the student form, and a forged programme value rejected. Edit this line if any check behaved differently.
- Test data note: BC already holds test students from Milestone 3 (for example ID 23456789). Use different ID numbers for portal tests so the Milestone 6 sync does not hit the duplicate rule, and dates of birth in Nov-Feb for the BC license.

## Milestone 5 progress (Step 5) and milestone review

- Home page now shows the right call to action for anonymous users, Students, Admins and role-less accounts. Privacy notice drafted (retention period and contact left as placeholders for LUC) and linked from the consent box (new tab, rel=noopener). AccessDenied has a Back to home button. Status page shows Last updated. Layout branding changed to Lakeside University College; the stylesheet file name in _Layout was deliberately left alone.
- FR-09 history: with one submission per account and no sync, the only history is the single entry with its dates. A real timeline needs the IntegrationAttempts table (Milestone 6).
- Review: students only ever reach their own submission because the user ID comes from the login cookie and no ID appears in any URL. Logging reviewed with git grep: IDs only.
- Milestone 5 complete.

## Open issues (additions)

- FR-02 change-password page not built; password reset and email confirmation wait for a Notifications module (needs an email sender).
- Privacy notice needs LUC to supply the retention period and the data protection officer contact.
- Erase-my-data process still needed. Consider a unique index on (IdDocumentType, IdNumber) in the portal database.
- HTTPS and production configuration before any real deployment.

## Milestone 6 progress (Step 1)

- Plan: 1 authentication, configuration and connection check; 2 integration client (create and look up students); 3 real lookups from BC; 4 sync flow with IntegrationAttempts; 5 background retry worker; 6 least-privilege service account and admin page for failed syncs.
- Authentication decision: Windows authentication. OAuth/Entra is a cloud pattern and not configured here; Basic with a web service access key needs credential type NavUserPassword, but this server uses Windows, and changing it would change sign-in for everyone. If BusinessCentral:Username is set the app uses that named account (explicit credentials); otherwise it uses the identity of the running process (the developer in Development, the app pool identity under IIS).
- Added Integration/ folder: BusinessCentralOptions (with startup validation: absolute URL, https unless loopback, company ID set, timeout 1-300 s), IBusinessCentralClient with CheckConnectionAsync, BusinessCentralClient, and BusinessCentralServiceExtensions (typed HttpClient with base address api/luc/registration/v1.0/companies({id})/ and the credential handler).
- Admin/Integration page shows a connection check with messages that never include the response body.
- Tested: connected (200); wrong port (could not reach); wrong company (404); wrong explicit credentials (401). Secrets overrides removed afterwards. Edit this line if any check behaved differently.
- SECURITY OPEN ISSUE: until Step 6 the portal calls BC as the developer's own account, which has far more permission than the API needs. Create a dedicated least-privilege service account and permission set before any real use.

## Milestone 6 progress (Step 2)

- Added Integration/BcResult (outcomes: Success, NotFound, TemporaryFailure, PermanentFailure), BcDtos (BcStudentRequest, BcStudent, BcList, error envelope) and BcStudentMapper. The request never contains studentNumber, status, admissionDate or yearOfStudy: BC owns them.
- Client: FindStudentBySubmissionAsync (GET students?$filter=portalSubmissionId eq {guid}) and CreateStudentAsync (POST students). JSON options: camelCase, enums as text, nulls omitted, UTC timestamps marked as UTC.
- Classification: 400/409/422 are permanent (BC refused the data). Everything else non-2xx, network errors, timeouts and unreadable responses are temporary. 401/403/404 are deliberately temporary because they indicate portal configuration problems, so a fixed setting lets the submission succeed without the student re-entering data. If POST succeeds in BC but the answer is lost, the retry finds the record by submission GUID and adopts it.
- Error text kept for admins is BC's error code and message capped at 300 characters, never the request body, and is never shown to students. Our AL messages contain no personal data; platform messages could echo a value.
- TEMPORARY: Controllers/DiagnosticsController (admin only, Development only, creates data from GET). Delete at the end of Step 4.
- Tested through the diagnostics tool: create (201, student number returned). Deleted the diagnostic students in BC afterwards.

## Milestone 6 progress (Step 3)

- Added AL API page 50117 "LUC Country API" (read-only, entity set countries, code and name) on Country/Region, so the portal keeps a single base address, authentication path and contract. Countries added in the Lakeside company: UGA, TZA, RWA (three-letter codes, matching KEN). Object ID clash check run against libManagement.
- Client: GetOpenProgrammesAsync (filter openForRegistration eq true) and GetCountriesAsync. DTOs BcProgramme and BcCountry.
- Services/BusinessCentralRegistrationLookups replaces the static lists in Program.cs (AddMemoryCache). Policy: fresh copy for 10 minutes; if BC fails, use the last known good copy and recheck after 1 minute; if nothing was ever loaded, throw LookupUnavailableException. StaticRegistrationLookups is kept as a fake for Milestone 7 tests.
- RegistrationService returns a temporary-unavailable error if lookups fail. RegistrationController uses TryPopulateAsync and returns a 503 Unavailable view. The static fallback was rejected on purpose because it could offer a programme that has since closed.
- The portal enforces open-for-registration by checking posted programme codes against the open list; BC does not block staff from assigning a closed programme.
- Tested: dropdowns from BC, toggling Open for Registration in BC (visible after the cache expires or a restart), forged closed programme rejected, unavailable page when BC is unreachable on a cold start. The stale-fallback path will be tested with a fake client in Milestone 7.
- Open issue: a persisted lookup snapshot would also cover a cold start while BC is down.

## Milestone 6 progress (Step 4)

- Added Data/IntegrationAttempt (one row per call to BC: operation, outcome, HTTP status, sanitised error, duration) with a Cascade link to its submission, and migration AddIntegrationAttempts. Admin-only data; never shown to students.
- Added Services/RetryPolicy (max 6 attempts; delays 1 min, 5 min, 15 min, 1 h, 4 h; pure function for testing), ISubmissionSyncService and SubmissionSyncService.
- State machine: Submitted/RetryPending -> Syncing (claimed with a single conditional UPDATE, so only one caller wins) -> Synced, RetryPending (temporary failure, attempts left), or Failed (permanent failure or retries exhausted).
- Flow per attempt: look the submission up by GUID in BC; adopt the record if found; create only on NotFound; record attempts and the new state in one SaveChanges. After BC answers the save uses CancellationToken.None. A cancelled or crashed attempt is moved back to RetryPending so nothing is left in Syncing (stuck rows from a hard crash are recovered by the worker in Step 5).
- RegistrationController now calls TrySyncQuicklyAsync after saving (10-second budget, never throws), so students usually see the result at once; slow or failing attempts are left for the retry worker.
- Logs contain submission IDs, statuses and attempt numbers only.
- DiagnosticsController gained /Diagnostics/Sync?id=. It stays until the worker exists and is deleted at the end of Step 5.
- Tested: happy path (Lookup NotFound then Create 201, Synced, 1 attempt); temporary failure then manual retry (RetryPending then Synced, 2 attempts); adoption of an existing BC record (Lookup Success, no Create, same student number, no duplicate in BC); permanent failure from BC's duplicate-identity rule (Failed, 400). Edit this line if any check behaved differently. Test students deleted from BC afterwards.

## Milestone 6 progress (Step 6)

- Plan change: Step 6 is now the admin synchronisation page and the requeue action. The least-privilege service account becomes Step 7.
- Added Models/AdminViewModels and AdminController actions: SyncIssues (counts per status plus every submission that is not Synced, Failed first, at most 200), Submission (details, masked ID number showing only the last 3 characters, BC's error text, attempt history) and Requeue (POST with anti-forgery token).
- Requeue moves a submission from Failed to RetryPending only if it is still Failed (conditional UPDATE, so double clicks and stale pages are harmless), resets AttemptCount to 0 and makes it due now. The old attempt history is kept. The administrator's user ID is logged.
- Admin pages never show phone, email, date of birth or the full ID number. BC's error text is printed with Razor encoding (never Html.Raw) because it is untrusted text, and appears only on admin pages, never on student pages.
- Views: Admin/SyncIssues, Admin/Submission, Admin/_StatusBadge; link added on the admin home page.
- Tested: Florence Waita's failed submission was visible with BC's reason and attempt history; requeue without fixing the cause failed again with new attempts; after fixing the cause and requeuing it became Synced and left the list; a student account got Access Denied. Edit this line if any check behaved differently.
- Open issues: there is no screen to correct or resubmit a submission, so data errors must be fixed by registry staff in Business Central (candidate feature: correct and resubmit). A proper audit table for admin actions is a later hardening.

- Codeunit 7233 (Master Data Management, a platform hook that runs on every insert) cannot be referenced from AL: by name the compiler says it is missing (AL0185), by ID it refuses (AL0653). Its Execute permission is therefore granted by a tenant permission set created in Business Central, LUC PORTAL EXTRA (Codeunit 7233, Execute), assigned to LUC_PortalSvc alongside LUC PORTAL API.
- A later 403 identified another missing permission: `CodeUnit 36951 Initialization: Execute: Base Application`. Add only Execute on Codeunit 36951 to the existing tenant permission set LUC PORTAL EXTRA, then ensure that set is assigned to LUC_PortalSvc. Keep the AL permission set and other service-account assignments unchanged; do not grant SUPER or a broad application role. This is a BC-side permission because this Base Application object is not part of the portal extension's AL permission set.
- Business Central reports a missing permission as HTTP 403 (Internal_ServerError), so no change to the client's classification was needed (Part F skipped).
- Hardening candidate: the service account can read whole student records through the student API. A narrow read-only lookup page exposing only id, studentNumber, status and portalSubmissionId would reduce what a compromised portal could read.

## Milestone 6 progress (Step 7) and milestone review

- Created a local Windows account LUC_PortalSvc (member of Users only, password never expires, cannot change it) and a Business Central user DESKTOP-OQMG0BP\LUC_PortalSvc holding only the permission set LUC PORTAL API.
- AL permission set 50120 "LUC PORTAL API" (AL/src/PermissionSets): execute on the three API pages; student table Read and Insert only; Read on programme, setup and country tables; the number-series permissions needed to assign a student number (final list found by testing, see the file). No delete, no modify on students.
- Method: start from a reasoned set, call the API as the service account from PowerShell, add each permission BC names in its denial, republish, repeat. Negative test: the standard customers and vendors endpoints are refused for this account.
- The portal uses the account through user secrets (BusinessCentral:Domain, Username, Password). Under IIS, run the app pool as this account and remove those secrets. In Development the process still runs as the developer, and the explicit credentials are what BC sees.
- Part F (only if BC reports permission denials as HTTP 400): messages containing "permission" are classified as temporary, so a permission mistake does not permanently fail students. 
- Tested: connection check as the service account, a full registration synced as the service account, standard customers and vendors refused, and (optional) removing Insert on LUC Student made creates fail visibly on the admin page until restored.
- Milestone 6 review: FR-06 (send to BC), FR-07 (store BC id and student number), FR-08 (duplicates: lookup by submission GUID, BC-side checks), FR-10 (failures logged and retried by the worker) and FR-12 (admin visibility and requeue) are covered. NFR-02 (credentials never in the browser or Git), NFR-05 (a BC outage loses nothing), NFR-06 (BC code only in Integration/) and NFR-07 (attempts logged) are met.
- Milestone 6 complete.

## Open issues (additions)

- No screen to correct and resubmit a failed submission (candidate feature).
- Audit table for admin actions (requeue is currently only a log line).
- A persisted lookup snapshot would cover a cold start while BC is down.
- Delete the Perm Check and other test students from BC before demonstrating the system.

## Milestone 7 progress (Step 1)

- Plan: 1 test project and pure-logic tests; 2 form validation and registration service tests (in-memory SQLite); 3 sync flow tests with a fake Business Central client (states, lost response, retry limits, claim); 4 lookup tests (cache, stale fallback); 5 authorization and HTTP tests (WebApplicationFactory); 6 security and data-integrity review.
- Created DOTNET/LUC.StudentPortal.Tests (xUnit, net10.0), added to the solution, referencing the portal project. Test folders mirror the portal's folders. Remember: pin NuGet packages to 10.0.x where the package targets a framework version (NU1202 lesson from Milestone 4).
- Tests: PhoneNumbers (valid and invalid formats), RetryPolicy (backoff schedule, exhaustion, MaxAttempts), BcStudentMapper (idempotency key, renamed fields, unset gender, UTC marking, and a design guard that the request type contains no BC-owned fields).
- BUG FOUND BY TESTS: PhoneNumbers accepted a +254 number with a missing or extra digit as a generic international number. Fixed: a +254 number must be a valid Kenyan mobile. Consequence: Kenyan landlines are rejected on purpose (registration wants a reachable mobile).
- 36 tests, all passing after the fix.

## Milestone 7 progress (Step 2)

- Test infrastructure: Microsoft.EntityFrameworkCore.Sqlite pinned to 10.0.x in the test project; FrameworkReference Microsoft.AspNetCore.App added (the view models use MVC types). Support/TestDatabase (in-memory SQLite, one per test, shared open connection), TestData (ValidForm, Submission; dates computed from today), FormValidator (same attribute and IValidatableObject rules as MVC), FakeLookups (UnavailableLookups, HookedLookups).
- Why SQLite and not EF Core's InMemory provider: InMemory is not relational, so it would hide the unique index on UserId and does not support ExecuteUpdate (used by the sync claim). Limit: SQLite is not SQL Server (text comparison rules can differ).
- RegistrationFormViewModelTests: required fields, name characters, length, date of birth boundaries (exactly 16 and 80 accepted, one day outside rejected, future rejected), national ID (7-8 digits) and passport (6-15 letters and digits) rules, document type, phone, forged enum values, consent, admission reference. Characterisation test: cross-field rules only appear after the simple rules pass.
- RegistrationServiceTests: saved fields (phone normalised, academic year from configuration, email from the account, consent time), trimming and nulls, passport upper-casing, one submission per account, a deterministic double-click race (a competing save between our check and our save returns AlreadySubmitted through the unique index), duplicate identity documents across accounts (case-insensitive; same number with a different document type is allowed), forged programme and nationality codes, missing consent or date of birth refused, no academic year configured, lookups unavailable, GetForUser isolation.
- All tests passing. Edit this line if any test failed and was fixed (note what it found).
