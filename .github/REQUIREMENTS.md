# SiteTrack — Automated Pull Request Review & Requirements Specification

> **Source of Truth:** Derived from `SiteTrack_Final_Project_Brief.pdf` (Dalil Academy, 11 pages) and `SiteTrack_Complete_Implementation_Guide_AR.pdf` (50 pages).  
> **Intended Consumer:** Automated PR Review / Approval Gate (evaluates diffs, linked issue, and checks to either **APPROVE** or **REJECT** with an actionable issue-linked review comment).

---

## 1. Automated PR Evaluation Protocol

Evaluate every Pull Request (PR) in strict order. **Do not** require an entire unimplemented module in a single scoped PR; instead, enforce **Universal Invariants** on all changed files and **Requirement Gates** for every requirement touched by or linked to the PR.

### 1.1 Normative Levels (What Causes Rejection vs. Non-Blocking Notes)

| Tier | Origin | PR Gate Behavior |
| :--- | :--- | :--- |
| **MANDATORY (`MUST`)** | `SiteTrack_Final_Project_Brief.pdf` (and `[Original Source]` / `[A. Original Requirement]` blocks in the Guide) | **Blocking.** Any violation or omission in the PR's scope **REJECTS** the PR. |
| **CODEBASE / ARCHITECTURE** | Brief Sec 7 + Project Onion Architecture (`SiteTrack.Core`, `SiteTrack.Infra`, `SiteTrack.API`) & Angular layered structure | **Blocking** if it introduces broken references, circular dependencies, or bypasses the service layer for state/auth rules. |
| **RECOMMENDED (`SHOULD`)** | Guide sections labeled `مقترح التنفيذ` (`Implementation Proposal`) or `افتراض / توصية` (`Assumption / Recommendation`) | **Non-blocking** unless it conflicts with a `MUST` rule or breaks existing frontend/backend contracts. Never reject solely because an endpoint path, DTO name, or Angular component name differs from a Guide *proposal* (exception: paths explicitly named in the Brief such as `/hangfire`, `docs/erd.png`, `docs/screenshots/`, `appsettings.Example.json`, `README.md`). |
| **OPTIONAL (`EXTRA CREDIT`)** | Brief Sec 10.1 (`AuditLog`, `Gantt chart`) | **Scoped.** Only evaluate when touched by the PR. Reject if it breaks any `MUST` rule or weakens existing validation/permissions. |

### 1.2 Review Sequence

1. **Identify PR Scope & Verify Issue Alignment:**
   - Read PR title, description, branch name, labels (`backend`, `frontend`, `bug`), and full linked issue details (`title`, `body`, `state`, `labels`, `mode`: `closes` for `Closes/Fixes/Resolves #<id>` vs `refs` for `Refs #<id>`).
   - Map changed files to affected modules and Requirement IDs (`FR-01`–`FR-28`, `Sec 4`, `Sec 5`, `Sec 6.1`, `Sec 6.2`, `Sec 7`, `Sec 8`, `Sec 9`, `Sec 10.1`).
   - **PR-to-Issue Alignment Gate:**
     - **Missing / Already-Closed Issue:** Reject if no valid linked issue exists, or if a `Closes/Fixes/Resolves #<id>` PR targets an issue that is already `CLOSED` (unless `Refs #<id>` is used).
     - **Closing PR (`mode: closes`):** Verify every requirement and `- [ ]` task item in the linked issue is satisfied by the PR diff and/or existing `main` codebase (auto-ticking satisfied code and CI-verified build/test items; do not allow auto-merge if any `- [ ]` task on a closing issue remains incomplete or unchecked — switch to `Refs #<id>` for partial work).
     - **Partial PR (`mode: refs`):** Verify the PR changes align with the referenced issue without rejecting for remaining unimplemented tasks on that issue.
     - **Scope Discipline:** Allow necessary shared wiring (`Program.cs` DI, shared interfaces/exceptions). Warn (non-blocking) on minor cleanups, and **reject** if the PR bundles another unrelated feature or module outside the linked issue.
   - Respect layer scope: if a PR is explicitly scoped to `backend` only, verify backend completeness, API contracts, authorization, DB rules, and tests; do not reject for missing Angular UI unless the linked issue includes frontend scope (and vice versa). **Never** accept frontend-only enforcement without corresponding backend enforcement on security/state rules.
2. **Run Universal Blocking Gates (Section 2):** Check secrets, `.gitignore` / excluded artifacts, Git/PR hygiene, security/RBAC, DB/UTC/decimal rules, state-machine safety, and build/test health.
3. **Run Requirement-Specific Gates (Sections 3–8):** Check every functional, data-model, workflow, PWA, Hangfire, deliverable, and extra-credit requirement applicable to the PR.
4. **Render Verdict (Section 1.3):**
   - **APPROVE** only if Issue Alignment, all Universal Gates, and all Applicable Requirement Gates pass, and compilation/tests succeed with zero blocking defects.
   - **REJECT (`REQUEST_CHANGES`)** if any blocking rule fails, issue alignment/scope fails, an edge case/validation/status code is broken, or required PR metadata/screenshots/issue links are missing.

### 1.3 Required Review Output Format

#### When Approved
```markdown
### SiteTrack Reviewer: APPROVED
**Issue / Scope:** #<issue-number> (<FR-XX / Section>)

#### Issue Alignment
- **Linked Issue:** #<issue-number> (`<closes|refs>`, `<issue-title>`)
- **Requirements / Tasks Match:** <summary of satisfied issue requirements and task items verified in code>
- **Scope Check:** <in-scope / shared wiring only>

#### Verification Summary
- [x] Git & PR hygiene (`Closes/Refs #<id>`, branch from `main`, scoped commits, UI screenshot if applicable)
- [x] Security & secrets scan (no secrets, no build artifacts, API RBAC & membership enforced)
- [x] Domain, DB & state-machine rules (UTC dates, `decimal(18,2)`, service-layer transitions)
- [x] Requirement acceptance criteria (`<list checked FRs/Sections>`)
- [x] Build & test verification

*(Optional non-blocking suggestions from Implementation Guide, if any.)*
```

#### When Rejected
```markdown
### SiteTrack Reviewer: REJECTED (Changes Requested)
**Issue / Scope:** #<issue-number> (<FR-XX / Section>)

This pull request cannot be merged because one or more mandatory SiteTrack requirements, issue-alignment rules, or project rules failed.

#### Issue Alignment
- **Linked Issue:** #<issue-number or "None"> (`<closes|refs|missing>`, `<issue-title>`)
- **Requirements / Tasks Match:** <matched vs missing requirements/tasks verified against code>
- **Scope Check:** <in-scope / out-of-scope details>

#### Blocking Issues
1. **[<Rule or FR ID>] <Short issue title>**
   - **Location:** `<file path>:<line>` (or `PR Metadata / Commit History`)
   - **Violation:** <Exact mismatch against the requirement/rule>
   - **Required Fix:** <Concrete change needed to pass>

#### Passed Checks
- <List passing gates so the author knows what does not need rework>
```

---

## 2. Universal Blocking Gates (Checked on Every PR)

### 2.1 Secrets, `.gitignore`, and Clean Repository Rules (Brief Sec 8.1, 8.4, 9)
- **Zero Secrets:** Reject immediately if any file or commit diff contains real connection strings, passwords, JWT signing keys, SMTP passwords, or API keys.
- **Template Configuration:** `appsettings.Example.json` must list required configuration keys with empty or placeholder values only.
- **Excluded Artifacts:** Reject if `bin/`, `obj/`, `node_modules/`, `.angular/`, `dist/`, local upload binaries created during testing, or `.vs/` artifacts are committed, or if `.gitignore` stops excluding `bin/`, `obj/`, `node_modules/`, `.angular/`, `dist/`, and secret files.
- **Original Code:** Reject plagiarized/copied external projects (Brief Sec 9, 10.2).

### 2.2 Git & Pull Request Workflow Hygiene (Brief Sec 3, 8.1–8.4)
- **No Direct Push to `main`:** Changes must enter `main` via PR with at least 1 teammate approval and no force-push / history rewrite on `main`.
- **Issue Traceability:**
  - Linked GitHub issue title must begin with the Requirement ID (e.g., `FR-15 Move a task to In Review`) and carry appropriate labels (`backend`, `frontend`, `bug`).
  - PR description must reference the issue (`Closes #<issue-number>` / `Fixes #<id>` / `Resolves #<id>` when completing an open issue, or `Refs #<id>` for partial work) and explain what changed.
- **UI Screenshots:** Reject any PR modifying frontend templates/components/styles that omits screenshot evidence in the PR description (Brief Sec 8.3 step 4).
- **Branch & Commit Discipline:**
  - Branch created from latest `main` using an issue-scoped name (e.g., `feature/15-task-status`, `fix/40-report-photo-size`).
  - Commits must be incremental and clear (e.g., `feat: ... (#15)`, `fix: ... (#15)`, `refactor: ... (#15)`), authored from the contributor's own Git account (`Co-authored-by: Name <email>` allowed for pair programming).
  - Reject unexplained "big bang" single commits dumping an entire module at once (Brief Sec 8.4), and remember EF migrations / `package-lock.json` do not count as authored feature work.
- **Pre-Approval Verification:** Code must compile with zero errors (and pass existing/new tests); reviewer must not merge their own PR without review.

### 2.3 Tech Stack & Layered Architecture Rules (Brief Sec 5, 7; Guide Sec 8.1)
- **Backend:** ASP.NET Core Web API, EF Core with `Npgsql` (PostgreSQL), JWT Bearer Authentication, `Swagger` / OpenAPI with JWT `"Authorize"` button enabled.
- **Frontend:** Angular, Reactive Forms, HTTP interceptors, route guards, `@angular/pwa`.
- **Libraries (when implementing the corresponding feature):**
  - Background jobs: `Hangfire` + `Hangfire.PostgreSql`.
  - Report export: `QuestPDF` (PDF) and `ClosedXML` (Excel).
  - Charts: `ng2-charts` or equivalent Angular chart library.
  - Email: `MailKit` or equivalent SMTP library.
- **Layer Separation:** Business rules, RBAC/project-membership checks, and state-machine transitions must execute in the API/service layer — never solely in Angular UI and never bypassed by controllers writing directly to `DbContext` without validation.

### 2.4 Global Data, Security & File Upload Invariants (Brief Sec 2, 4, 5, 6.1)
- **UTC Everywhere:** Every persisted and compared timestamp (`CreatedAt`, `StartDate`, `PlannedEndDate`, `DueDate`, `CompletedAt`, `ClosedAt`, `JoinedAt`, `UploadedAt`, `Timestamp`, `ReportDate`) must use UTC (`DateTime.UtcNow` / `DateTimeKind.Utc`). Reject `DateTime.Now` or unnormalized `Local`/`Unspecified` timestamps written to PostgreSQL `timestamptz`.
- **Money Precision:** All monetary columns (specifically `Project.Budget`) must map to `decimal(18,2)`.
- **File Upload Hard Limit:** Server-side API upload endpoints (profile photo, project cover photo, daily report photos, snag before/after photos, project documents) must reject files larger than **2 MB** (`400 Bad Request`) and validate allowed extensions/content types.
- **User Identity Integrity:** Authenticated endpoints acting on "current user" (`profile/me`, task author/actor, report author, snag reporter, notification owner) must read `UserId` and `Role` from validated JWT claims, never trusting a client-supplied `userId` parameter to impersonate another user.

---

## 3. Roles & Permissions Matrix (Brief Sec 2; Guide Sec 2.1–2.2)

### 3.1 Roles & General Rules
- Exactly **3 system roles**: `Admin`, `Project Manager` (or `ProjectManager`), `Site Engineer` (or `SiteEngineer`). Ensure `[Authorize(Roles = ...)]` and JWT role claims match the seeded `Role.Name` convention consistently across the codebase.
- **No public sign-up.** Only `Admin` creates staff accounts.
- **Unauthenticated visitor** sees only the login page; protected API endpoints return `401 Unauthorized` without a valid JWT.
- **API Enforcement Mandatory:** Every row below **MUST** be enforced on the backend API (returning `401` or `403` as appropriate), not merely hidden in Angular.

### 3.2 Complete Permissions Matrix

| Action | Site Engineer | Project Manager | Admin | Mandatory API Enforcement Rules |
| :--- | :--- | :--- | :--- | :--- |
| **Log in, edit own profile** | Yes | Yes | Yes | Login allows anonymous; profile endpoints `[Authorize]` and derive `UserId` strictly from JWT claims. |
| **View projects** | Member projects only | Own projects (and member projects) | All | List queries filter by scope; single-project endpoints return **`403 Forbidden`** if non-member (unless `Admin`). |
| **Create & edit projects, manage members** | No (`403`) | Own projects (`403` on others') | All | Role restricted to PM + Admin; edit/member ops verify `project.ManagerId == currentUserId` unless `Admin`. |
| **Create, edit, assign tasks** | No (`403`) | Own projects (`403` on others') | All | Role restricted to PM + Admin; verify project ownership (unless `Admin`), project not `Completed`, and `AssigneeId` is a member of that project. |
| **Change status of a task** | Own tasks only (`up to InReview`) | Own projects (all statuses) | All | Enforced in service layer per **Table 5.1**: SE can only act when `AssigneeId == currentUserId` and can **never** move a task to `Done`, `Approve`, `Return`, or `Unblock`. |
| **Submit a daily report** | Member projects | Own projects | **No (`403`)** | **`Admin` is strictly forbidden from submitting daily reports (`403 Forbidden`).** Allowed only for SE/PM who are members/owners of the project. |
| **Log a snag** | Member projects | Own projects | All | Authenticated user must be a member/owner of the project (or `Admin`). |
| **Mark an assigned snag as fixed** | Own snags | Own snags | All | Must verify `snag.AssignedToId == currentUserId` (unless `Admin`) and require after-photo. |
| **Assign, verify, close, or reopen a snag** | No (`403`) | Own projects (`403` on others') | All | Role restricted to PM + Admin; verify `project.ManagerId == currentUserId` (unless `Admin`). |
| **Upload project documents** | Member projects | Own projects | All | Authenticated user must be a member/owner of the project (or `Admin`). |
| **Manage users and roles** | No (`403`) | No (`403`) | Yes | Strictly `[Authorize(Roles = "Admin")]`. |
| **Dashboard** | Own tasks | Own projects | Full | Data scoped strictly by role in service/query layer (no cross-PM or company data leaked to PM/SE). |
| **Export reports (PDF/Excel)** | No (`403`) | Own projects (`403` on others') | All | Strictly PM (own projects) + Admin; Site Engineer gets `403`. |
| **Hangfire dashboard (`/hangfire`) & manual job triggers** | No (`403`) | No (`403`) | Yes | Protected by Admin-only auth filter / `[Authorize(Roles = "Admin")]`. |

---

## 4. Functional Requirements Acceptance Gates (`FR-01` to `FR-28`)

### 4.1 Accounts & Authentication (`FR-01` – `FR-06`)

- **`FR-01` Admin Creates Staff Accounts**
  - **MUST:** Only `Admin` can create accounts (`403` for PM/SE); no public registration endpoint exists.
  - **MUST:** Captures `FullName`, `Email` (unique), `PhoneNumber`, `JobTitle`, and `RoleId` (valid role).
  - **MUST:** Reject duplicate email (`409 Conflict` or `400 Bad Request`).
  - **MUST:** Hash passwords (e.g., BCrypt / `PasswordHasher<User>`); never persist or return plaintext passwords. Default `IsActive = true`, `CreatedAt = UtcNow`.

- **`FR-02` Login & JWT Protection**
  - **MUST:** Authenticate via email + password and return signed JWT containing user ID and role claims.
  - **MUST:** Reject invalid credentials and deactivated accounts (`IsActive == false`) with `401 Unauthorized` (do not issue token).
  - **MUST:** Protected endpoints reject missing, malformed, or expired tokens with `401 Unauthorized` (`ValidateLifetime = true`).

- **`FR-03` Angular Token Storage, HTTP Interceptor & Expiration Redirect**
  - **MUST:** Angular stores JWT, attaches `Authorization: Bearer <token>` on every API request via an HTTP interceptor, and clears the token + redirects to `/login` when expired or upon receiving `401`.

- **`FR-04` Angular Route Guards & Role-Aware UI**
  - **MUST:** Unauthenticated users see only `/login`; `authGuard` / `roleGuard` block routes unauthorized for the current role; nav/action buttons hidden per role (while backend still enforces Matrix 3.2).

- **`FR-05` Own Profile Edit, Photo Upload & Password Change**
  - **MUST:** Any authenticated user can update own `FullName`, `PhoneNumber`, `JobTitle`, upload a profile photo (`<= 2 MB`, valid image type), and change own password.
  - **MUST:** Password change verifies current password first (reject wrong current password with `400`/`401`), confirms match/validation, and stores a new hash.
  - **MUST:** User cannot modify another user's profile via route/body tampering (`UserId` comes from JWT).

- **`FR-06` Admin User Management**
  - **MUST:** Admin-only (`403` otherwise): list users, search (by name/email), change role, and deactivate account (`IsActive = false`, preserving historical references—no hard delete of referenced users).
  - **MUST:** Deactivated user cannot log in. (Recommended guard: prevent Admin from deactivating their own active session account.)

### 4.2 Projects & Members (`FR-07` – `FR-10`)

- **`FR-07` Create Project**
  - **MUST:** Allowed for `Project Manager` and `Admin` only (`403` for SE).
  - **MUST:** Captures `Name`, unique `Code`, `ClientName`, `Location`, `StartDate`, `PlannedEndDate`, `Budget` (`decimal(18,2)`, `>= 0`), and `CoverPhoto` (if uploaded, `<= 2 MB` image).
  - **MUST:** Reject duplicate `Project.Code` (`409`/`400`), `PlannedEndDate < StartDate` (`400`), and negative `Budget` (`400`).
  - **MUST:** Store dates in UTC; link `ManagerId` and include manager in project access/membership so they can access their own project immediately.

- **`FR-08` Project Members & `403` Non-Member Isolation**
  - **MUST:** PM (owner) or `Admin` adds/removes members in `ProjectMember` (many-to-many with member's project role). SE or non-owner PM gets `403`.
  - **MUST:** Any non-member user (other than `Admin`) receives **`403 Forbidden`** on **every** endpoint scoped to that project (project details, updates, tasks, comments, daily reports, snags, documents, exports).

- **`FR-09` Server-Side Project List Pagination, Search, Filter & Sort**
  - **MUST:** `GET` projects endpoint executes **server-side** pagination (`Skip`/`Take` returning items + total count/paging metadata), search by `Name` or `Code`, filters (`Status`, `ManagerId`), and sorting (`PlannedEndDate`, `Progress`). Reject client-only in-memory pagination of the entire table.
  - **MUST:** Scope results by caller role (Admin = all, PM = own, SE = member projects).

- **`FR-10` Project Details Page & Progress Calculation**
  - **MUST:** Project details endpoint and Angular page display project metadata, member list, task progress (`% of tasks Done`, returning `0` safely when `totalTasks == 0`), latest daily reports, and open snags (`Status != Closed`).
  - **MUST:** Reject non-members with `403`.

### 4.3 Tasks (`FR-11` – `FR-15`)

- **`FR-11` Create & Assign Task**
  - **MUST:** PM (owner) or `Admin` only (`403` for SE or non-owner PM). Reject if project is `Completed` (`400`).
  - **MUST:** Fields: `Title`, `Description`, `Phase` (e.g., `Foundations`, `Structure`, `Finishing`), `AssigneeId`, `Priority`, `StartDate`, `DueDate` (UTC; `DueDate >= StartDate`).
  - **MUST:** `AssigneeId` **must** be a member of the target project (`400` if not a project member).
  - **MUST:** Initial `Status` is forced to `ToDo` server-side; notifies assignee (`FR-22` + `FR-23`).

- **`FR-12` Task List View & Kanban Board View**
  - **MUST:** API/UI support listing project tasks with filters for `assignee`, `phase`, `status`, and `overdue` (`DueDate < UtcNow && Status != Done`), plus an Angular Kanban board with one column per status (`ToDo`, `InProgress`, `InReview`, `Done`, `Blocked`).

- **`FR-13` Site Engineer "My Tasks" Across All Projects**
  - **MUST:** Dedicated endpoint/view showing tasks assigned to the logged-in user across all their projects, sorted ascending by `DueDate` (`OrderBy(t => t.DueDate)`), clearly indicating `Overdue` items.

- **`FR-14` Task Comment Thread**
  - **MUST:** Project members (and `Admin`) can view and post comments (`TaskComment`) on a task in chronological order. Non-members get `403`; empty/whitespace comment text rejected (`400`); mutations on `Completed` project rejected (`400`).

- **`FR-15` Task Lifecycle & Overdue Flag**
  - **MUST:** Follow **Table 5.1** strictly in the service layer (Section 6.1).
  - **MUST:** Compute/display `Overdue` whenever `DueDate < DateTime.UtcNow && Status != TaskStatus.Done` (`Done` tasks are never `Overdue`).

### 4.4 Daily Site Reports (`FR-16` – `FR-17`)

- **`FR-16` Submit Daily Site Report**
  - **MUST:** Allowed for `Site Engineer` (member projects) and `Project Manager` (own projects). **`Admin` receives `403 Forbidden`.** Non-members receive `403`. Reject if project is `Completed` (`400`).
  - **MUST:** Fields: `ReportDate`, `Weather`, `WorkersCount`, `WorkDone`, `Problems`, and **1 to 6 photos** (`PhotoUrls`).
  - **MUST:** Reject `< 1` or `> 6` photos (`400`), reject any photo `> 2 MB` (`400`), and enforce uniqueness per `(ProjectId, AuthorId, ReportDate)` via DB unique index + graceful `400`/`409` API error.

- **`FR-17` Daily Reports Timeline & Full-Size Photo Viewer**
  - **MUST:** Project page/endpoint displays daily reports as a timeline (newest first) and allows authorized project viewers to open any report and inspect photos at full size (modal/lightbox). Non-members get `403`.

### 4.5 Snags / Defects (`FR-18` – `FR-20`)

- **`FR-18` Log Snag**
  - **MUST:** Any project member (or `Admin`) logs a snag (`403` for non-member). Reject if project is `Completed` (`400`).
  - **MUST:** Fields: `Title`, `Location` on site, `Severity` (`Minor`, `Major`, `Critical`), and **required** `Photo` (`<= 2 MB`). Initial `Status = Open`.

- **`FR-19` Assign & Fix Snag**
  - **MUST:** PM (owner) or `Admin` assigns `Open` snag with a `DueDate` to a **project member** (`400` if assignee not a member; `403` for SE/non-owner PM). Transitions to `Assigned` and triggers notification + email (`FR-22`, `FR-23`).
  - **MUST:** Assigned user (or `Admin`) marks `Assigned` snag as `Fixed` and **must** upload an `AfterPhoto` (`<= 2 MB`; reject missing after-photo with `400`). Non-assignee SE gets `403`.

- **`FR-20` Verify/Close or Reopen Snag**
  - **MUST:** PM (owner) or `Admin` verifies a `Fixed` snag -> `Closed` (sets `ClosedAt = UtcNow`; `Closed` is final), OR reopens a `Fixed` snag -> `Assigned` with a **required** non-empty `ReopenReason` (`400` if missing), triggering notification + email (`FR-22`, `FR-23`). Reject if project is `Completed` (`400`).

### 4.6 Documents, Notifications & Background Jobs (`FR-21` – `FR-24`)

- **`FR-21` Project Documents & Automatic Versioning**
  - **MUST:** Project members (and `Admin`) upload PDF or image documents (`<= 2 MB` or validated safe size/type; `403` for non-member; `400` if project `Completed`) with a `Category` (e.g., drawings, permits, contracts).
  - **MUST:** Uploading a document with the same `Name` (case-insensitive within the same `ProjectId`) creates a new row with `Version = maxVersion + 1`, preserves all previous versions in DB and on storage (unique file paths on disk so old versions never get overwritten and remain downloadable), and enforces unique `(ProjectId, Name, Version)`.

- **`FR-22` In-App Notifications & Navbar Unread Counter**
  - **MUST:** Store in-app notifications (`Notification`) and display an unread counter in the Angular navbar + mark-as-read capability (`IsRead = true`).
  - **MUST:** Automatically trigger for all **5 required events**:
    1. Task assigned (`FR-11`)
    2. Task sent for review (`Sec 5.1`)
    3. Task returned (`Sec 5.1`)
    4. Snag assigned (`Sec 5.2`)
    5. Snag reopened (`Sec 5.2`)
    *(Plus task blocked notification to manager per Guide Sec 5.1 and Hangfire overdue/missing-report reminders per Sec 6.2.)*
  - **MUST:** Users only access and mark read their own notifications (`UserId == currentUserId`).

- **`FR-23` Email Notifications via SMTP (MailKit / Mailtrap / smtp4dev)**
  - **MUST:** Send emails for the same 5 events using configurable SMTP settings (`User Secrets` / environment variables; **never** hardcoded passwords in `appsettings.json`).
  - **RECOMMENDED:** Dispatch email sending reliably without leaving core transactional operations broken if SMTP is configured for local test inbox (`smtp4dev` / `Mailtrap`).

- **`FR-24` Hangfire Recurring Background Jobs**
  - **MUST:** Configured with **`Hangfire.PostgreSql`** storage.
  - **MUST:** `/hangfire` dashboard is protected so **only `Admin`** can open it (`401`/`403` for others).
  - **MUST:** Implement all **3 recurring jobs**, operating **only on projects where `Status == Active`**:
    1. **Overdue tasks** (recurring every morning): each assignee with overdue tasks receives **one** consolidated email and in-app notification listing their overdue tasks (not one spam email per task).
    2. **Missing daily report** (recurring every evening at 6 PM / `18:00`): `Site Engineer` members on an `Active` project who have not submitted today's daily report receive a reminder.
    3. **Weekly summary** (recurring every Sunday morning): each manager receives one email per active project summarizing tasks done this week, overdue tasks, and new & open snags.
  - **MUST:** Provide an **Admin-only** button/endpoint (`[Authorize(Roles = "Admin")]`) that triggers each recurring job immediately for demo testing.

### 4.7 Dashboard & Export Reports (`FR-25` – `FR-28`)

- **`FR-25` Dashboard 4 KPI Cards**
  - **MUST:** Compute and display:
    1. **Active projects:** projects with `Status == Active` (in user's scope).
    2. **Overdue tasks:** tasks with `DueDate < UtcNow && Status != Done` (in user's scope).
    3. **Open snags:** snags with `Status != Closed` (in user's scope).
    4. **Average progress:** average `% of Done tasks` across `Active` projects (handle 0 tasks or 0 active projects without divide-by-zero).

- **`FR-26` Dashboard 2 Charts**
  - **MUST:** Provide data & chart UI for:
    1. **Tasks completed per week (last 8 weeks, line chart):** buckets for all 8 trailing weeks (`Status == Done` & `CompletedAt` within week), returning `0` for weeks with no completions.
    2. **Open snags by severity per project (bar chart):** `Status != Closed`, grouped per project across `Minor`, `Major`, `Critical`.

- **`FR-27` Role-Specific Dashboard Scoping**
  - **MUST:** `Admin` sees full metrics across all projects; `Project Manager` sees metrics/charts strictly for their **own** projects; `Site Engineer` sees their **own tasks** only (no company-wide or peer PM metrics exposed).

- **`FR-28` Export Project Progress Report (PDF & Excel)**
  - **MUST:** PM (own projects) or `Admin` only (`403` for SE or non-owner PM).
  - **MUST:** Generate valid downloadable **PDF** (`QuestPDF`, `application/pdf`) and **Excel** (`ClosedXML`, `.xlsx`) files.
  - **MUST:** Both formats include all **6 required sections**:
    1. Project details
    2. Progress percent
    3. Tasks by status
    4. Overdue tasks
    5. Open snags
    6. Last 7 daily reports

---

## 5. Data Model & Database Integrity Rules (Brief Sec 4; Guide Sec 4)

### 5.1 Required Entities & Schema Completeness
Using **EF Core Code First with migrations** against **PostgreSQL**, none of the following **8 core entities + `ProjectDocument` + `ProjectMember`** or their relationships may be removed (additional fields are permitted):

1. `User`: `Id, RoleId, FullName, Email, PhoneNumber, JobTitle, PhotoUrl, IsActive, CreatedAt` (+ password hash).
2. `Role`: `Id, Name`.
3. `Project`: `Id, Name, Code, ClientName, Location, StartDate, PlannedEndDate, Budget, CoverPhotoUrl, Status, ManagerId` (`Status`: `Planning, Active, OnHold, Completed`).
4. `ProjectTask`: `Id, ProjectId, Title, Description, Phase, AssigneeId, Priority, Status, StartDate, DueDate, CompletedAt, ReturnReason` (`Status`: `ToDo, InProgress, InReview, Done, Blocked`).
5. `TaskComment`: `Id, TaskId, AuthorId, Text, CreatedAt`.
6. `DailyReport`: `Id, ProjectId, AuthorId, ReportDate, Weather, WorkersCount, WorkDone, Problems, PhotoUrls, CreatedAt`.
7. `Snag`: `Id, ProjectId, Title, Location, Severity, Status, ReportedById, AssignedToId, DueDate, PhotoUrl, AfterPhotoUrl, ReopenReason, ClosedAt` (`Severity`: `Minor, Major, Critical`; `Status`: `Open, Assigned, Fixed, Closed`).
8. `Notification`: `Id, UserId, Title, Message, Link, IsRead, CreatedAt`.
9. `ProjectDocument`: `Id, ProjectId, Name, Category, FileUrl, Version, UploadedById, UploadedAt`.
10. `ProjectMember` (many-to-many `Project <-> User`): `ProjectId, UserId`, plus member's role on the project (`ProjectRole`).

### 5.2 Required Relationships & Database Constraints
- **One-to-many:** `Role -> User`; `Project -> ProjectTask`; `ProjectTask -> TaskComment`; `Project -> DailyReport`; `Project -> Snag`; `User (Manager) -> Project`; `User -> Notification`; `Project -> ProjectDocument`.
- **Many-to-many:** `Project <-> User` via `ProjectMember`.
- **Mandatory Constraints & Indexes:**
  - Unique index on `DailyReport (ProjectId, AuthorId, ReportDate)`. *(Note from Guide Sec 4.2: follow this exact composite unique key verbatim unless explicitly revised by the instructor.)*
  - Unique index on `Project.Code`.
  - Unique index on `User.Email`.
  - Unique index on `ProjectDocument (ProjectId, Name, Version)` (prevents version collisions).
  - `Project.Budget` configured as `decimal(18,2)`.
  - All date/time columns stored in **UTC**.
- **Migrations:** Any schema change in entities/configurations must include a valid EF Core migration generated cleanly (and no broken snapshot).

### 5.3 Startup Seed Data (Brief Sec 4)
On first run, idempotent seeding must populate:
- 3 roles (`Admin`, `Project Manager`/`ProjectManager`, `Site Engineer`/`SiteEngineer`)
- 1 Admin, 2 Project Managers, 4 Site Engineers (7 users total)
- 3 projects
- At least **40 tasks** across all 5 statuses (including overdue tasks and completed tasks with `CompletedAt` across recent weeks so dashboard charts render realistic numbers)
- **20 daily reports** with photos
- **15 snags** across all 4 statuses and severities

---

## 6. State Machines & Workflow Rules (Brief Sec 5; Guide Sec 5)

**Global State-Machine Rules:**
1. **Service-Layer Enforcement:** All transition rules below must live in the service layer. Any transition outside Tables 5.1 and 5.2 **MUST** fail with **`400 Bad Request`** and a clear error message.
2. **No Direct Status Editing:** Update DTOs (`UpdateTaskDto`, `UpdateSnagDto`, etc.) **MUST NOT** accept a raw `Status` field that lets clients override status directly.
3. **Project Status & Read-Only Guard:**
   - PM (own project) or `Admin` changes project status between `Planning`, `Active`, `OnHold`, `Completed`.
   - Background reminders run **only** for `Active` projects.
   - A **`Completed` project is read-only**: reject creating/editing/transitioning tasks, submitting daily reports, logging/modifying snags, uploading/modifying documents, or mutating members (`400 Bad Request`).

### 6.1 Table 5.1 — Task Lifecycle

| From | Action | Allowed Who | To | Mandatory Rules & Side Effects |
| :--- | :--- | :--- | :--- | :--- |
| `(none)` | Create | Project Manager (owner) / Admin | `ToDo` | Assignee must be a project member; notify assignee (in-app + email). |
| `ToDo` | Start | Assignee (or PM/Admin) | `InProgress` | None. |
| `InProgress` | Send for review | Assignee | `InReview` | Notify project manager (in-app + email). |
| `InReview` | Approve | Project Manager (owner) / Admin | `Done` | Record `CompletedAt` (UTC); project progress updates. |
| `InReview` | Return | Project Manager (owner) / Admin | `InProgress` | **`Reason` is required** (non-empty); save `ReturnReason`; notify assignee (in-app + email). |
| `ToDo` or `InProgress` | Block | Assignee or Project Manager (owner) / Admin | `Blocked` | **`Reason` is required** (non-empty); notify manager. |
| `Blocked` | Unblock | Project Manager (owner) / Admin | `InProgress` | None. |

- **`Done` is final:** Reject any transition out of `Done` (`400 Bad Request`).
- **Site Engineer restriction:** A Site Engineer can **never** move a task to `Done` directly (`400` / `403`).

### 6.2 Table 5.2 — Snag Lifecycle

| From | Action | Allowed Who | To | Mandatory Rules & Side Effects |
| :--- | :--- | :--- | :--- | :--- |
| `(none)` | Log | Any project member / Admin | `Open` | **`Photo` is required** (`<= 2 MB`). |
| `Open` | Assign | Project Manager (owner) / Admin | `Assigned` | **`Assignee` must be a project member**; `DueDate` set; notify assignee (in-app + email). |
| `Assigned` | Mark fixed | Assignee / Admin | `Fixed` | **`AfterPhoto` is required** (`<= 2 MB`). |
| `Fixed` | Verify | Project Manager (owner) / Admin | `Closed` | Record `ClosedAt` (UTC). |
| `Fixed` | Reopen | Project Manager (owner) / Admin | `Assigned` | **`Reason` is required** (non-empty); save `ReopenReason`; notify assignee (in-app + email). |

- **`Closed` is final:** Reject any transition out of `Closed` (`400 Bad Request`).

---

## 7. Angular PWA & Mobile Camera Requirements (Brief Sec 6.1; Guide Sec 6)

When a PR modifies PWA setup, camera capture, or media upload in Angular:
1. `@angular/pwa` installed and configured (`manifest.webmanifest` with app name, short name, icons, colors, and `"display": "standalone"`, plus `ngsw-config.json` caching app shell).
2. Daily report and snag forms use `<input type="file" accept="image/*" capture="environment">` (`multiple` allowed on daily report for 1–6 photos).
3. Browser-side image resizing/compression via HTML `<canvas>` (e.g., max width `1600px`, JPEG) before upload, paired with server-side `<= 2 MB` rejection.
4. Thumbnail preview of each selected photo with a button to remove individual photos before submitting.
5. Clear offline banner/message displayed when `navigator.onLine` / browser connectivity is offline.

---

## 8. Final Deliverables & Release Readiness (Brief Sec 9; Guide Sec 14)

When a PR touches final documentation, deliverables, or release setup:
- System runs end-to-end from a fresh clone (DB migrations + startup seed data + API + Angular).
- `appsettings.Example.json` present without secrets; zero secrets anywhere in repository history.
- Swagger documents all endpoints with working JWT `"Authorize"` button; all roles verified.
- `docs/erd.png` present (pgAdmin ERD exported from PostgreSQL database).
- `README.md` includes: project description, team members and what each owned, setup steps (DB, secrets, backend, frontend), demo logins for all 3 roles, and **5+ screenshots** stored in `docs/screenshots/`.

---

## 9. Optional Extra Credit Features (Brief Sec 10.1; Guide Sec 14.1)

Evaluate only if the PR explicitly implements one of these optional features. **Reject** if core mandatory requirements are incomplete/broken or if the extra feature bypasses core rules:

1. **Audit Log:**
   - Entity `AuditLog`: `Id, UserId, Action, EntityName, EntityId, Details, Timestamp` (UTC).
   - Records: role changes, account deactivation, project create and edit, member added or removed, task approve and return, snag verify and reopen.
   - **Admin-only** view/endpoint (`403` for PM/SE) supporting filters (`user`, `action`, `date range`) and pagination.
2. **Gantt Chart:**
   - Displays project tasks as timeline bars from `StartDate` to `DueDate`, grouped by `Phase` and colored by `Status` using a free library (e.g., `frappe-gantt`).
   - Dragging a bar calls the **normal task update endpoint** with the exact same authorization (`PM`/`Admin` only, project not `Completed`) and validation (`DueDate >= StartDate`, no direct `Status` overwrite).
