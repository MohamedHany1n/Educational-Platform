# Bug Reports

This document records the defects found and fixed during development and review of the Educational Platform.
Each report is based on a `fix:` commit in the `develop` branch. The commit hash lets anyone open the exact change
(`git show <hash>`).

**Severity scale**

| Level | Meaning |
|-------|---------|
| Critical | Security hole or data loss that can be exploited without special skill |
| High | Wrong behavior in a core flow (login, payment, enrollment) or a security weakness that needs some effort to exploit |
| Medium | Feature works but gives a wrong or misleading result |
| Low | Cosmetic or performance issue with no wrong data |

All bugs below have status **Fixed** and were verified as described in the "Verification" line of each report.

## Summary

| ID | Title | Area | Severity | Fixed in |
|----|-------|------|----------|----------|
| BUG-01 | Failed logins were not counted, so no account lockout | Login | High | `71781b4` |
| BUG-02 | Account status was revealed before the password was checked | Login | Medium | `71781b4` |
| BUG-03 | Default admin account with a fixed password in the source code | Security | Critical | `71781b4` |
| BUG-04 | Pages without an explicit `[Authorize]` did not require login | Security | High | `71781b4` |
| BUG-05 | Approve/reject registration worked on any account | Admin | High | `71781b4` |
| BUG-06 | Payment approval could be saved without its enrollment | Payments | High | `bc59c46` |
| BUG-07 | A payment request could be reviewed twice (approve and reject) | Payments | High | `bc59c46` |
| BUG-08 | Duplicate phone numbers allowed, and no length limit | Accounts | Medium | `bc59c46` |
| BUG-09 | Admin dashboard counts inconsistent and slow | Admin | Low | `bc59c46` |
| BUG-10 | More than one approved payment per enrollment under concurrent requests | Payments | High | `cbe6373` |
| BUG-11 | Parent saw exam attempts that were not fully graded | Parent | Medium | `4a01a98` |
| BUG-12 | Students could be asked to pay with no payment destination configured | Payments | Medium | `4a01a98` |
| BUG-13 | PDF receipts did not display in the admin receipt window | Admin | Low | `4a01a98` |
| BUG-14 | Exam score shown reversed in Arabic (RTL) pages | UI | Low | `16be292` |
| BUG-15 | Subscribe button active with no payment destination (error loop) | Payments | Medium | `16be292` |
| BUG-16 | Opening the notifications page changed data through a GET request | Notifications | Medium | `16be292` |

---

## Login and security

### BUG-01: Failed logins were not counted, so no account lockout

| Field | Value |
|-------|-------|
| Severity | High |
| Area | `AccountController.Login` |
| Fixed in | `71781b4` |

**Steps to reproduce**
1. Open the login page.
2. Enter a valid email with a wrong password many times in a row.

**Expected:** after several failures the account is locked for a while.
**Actual:** the sign-in call used `lockoutOnFailure: false`, so failures were never counted and an attacker could try passwords without limit.

**Fix:** the password is checked with `CheckPasswordSignInAsync(..., lockoutOnFailure: true)`. A locked account gets a clear message in Arabic.

**Verification:** failed attempts now lock the account (manual check on the login page).

### BUG-02: Account status was revealed before the password was checked

| Field | Value |
|-------|-------|
| Severity | Medium |
| Area | `AccountController.Login` |
| Fixed in | `71781b4` |

**Steps to reproduce**
1. Register a new student (the account stays pending).
2. On the login page, enter that email with any wrong password.

**Expected:** the same generic "wrong email or password" message as any other wrong login.
**Actual:** the page said the account was waiting for approval or suspended, so anyone who knew an email could learn its status without the password.

**Fix:** the password is checked first. The "waiting for approval or suspended" message is shown only after a correct password.

**Verification:** wrong password on a pending account now shows the generic message.

### BUG-03: Default admin account with a fixed password in the source code

| Field | Value |
|-------|-------|
| Severity | Critical |
| Area | `DbSeeder` |
| Fixed in | `71781b4` |

**Steps to reproduce**
1. Read `DbSeeder.cs` in the repository.

**Expected:** no credentials in source code.
**Actual:** the seeder created an admin with a fixed email and a fixed, weak password. Anyone with access to the repo could log in as admin on any deployment that kept the default.

**Fix:** the first admin comes from configuration (`SeedAdmin:Email`, `SeedAdmin:Password`, optional `SeedAdmin:FullName`), stored in User Secrets. If they are not set, no admin is created and a warning is logged. Creation errors are logged instead of ignored.

**Verification:** the repository no longer contains admin credentials; the app starts without an admin when the settings are missing.

### BUG-04: Pages without an explicit `[Authorize]` did not require login

| Field | Value |
|-------|-------|
| Severity | High |
| Area | `Program.cs`, controllers |
| Fixed in | `71781b4` |

**Steps to reproduce**
1. Without logging in, open a page whose controller has no `[Authorize]` attribute.

**Expected:** every page requires login except the public ones.
**Actual:** access control depended on each controller remembering to add `[Authorize]`; one missing attribute exposed a page.

**Fix:** a fallback authorization policy requires an authenticated user everywhere. The public controllers (`Home`, `Account`) are marked `[AllowAnonymous]`.

**Verification:** anonymous requests to protected pages redirect to the login page.

### BUG-05: Approve/reject registration worked on any account

| Field | Value |
|-------|-------|
| Severity | High |
| Area | `AdminService` (approve and reject user) |
| Fixed in | `71781b4` |

**Steps to reproduce**
1. As admin, send an approve or reject-and-delete request with the ID of a teacher, an admin or an active student.

**Expected:** only pending registration requests can be approved or rejected.
**Actual:** the actions did not check the account. Rejecting deleted the account, whatever its role or status.

**Fix:** a helper allows the action only for inactive Student or Parent accounts. Results of `UpdateAsync` and `DeleteAsync` are checked and an error message is returned on failure.

**Verification:** the actions now return "this account is not a pending registration request" for other accounts.

---

## Payments and enrollment

### BUG-06: Payment approval could be saved without its enrollment

| Field | Value |
|-------|-------|
| Severity | High |
| Area | `AdminRepository.ApprovePayment` |
| Fixed in | `bc59c46` |

**Steps to reproduce**
1. Approve a payment while the enrollment insert fails (for example, a duplicate enrollment created at the same moment).

**Expected:** the payment is approved only if the student is enrolled.
**Actual:** the status update and the enrollment insert were separate, so a payment could end as approved with no enrollment, or the request failed with a server error (500) on a duplicate.

**Fix:** one transaction wraps the conditional status update and the enrollment insert. A duplicate enrollment (SQL Server unique-index errors 2601/2627) keeps the approval instead of returning 500. Any other error rolls everything back.

**Verification:** automated tests for approve/reject sequencing and duplicate-enrollment prevention (new `EducationalPlatform.Tests` project, xUnit with SQLite in-memory). The SQL Server error mapping itself is not covered by SQLite and is noted in the test file.

### BUG-07: A payment request could be reviewed twice

| Field | Value |
|-------|-------|
| Severity | High |
| Area | `AdminRepository.RejectPayment` / `ApprovePayment` |
| Fixed in | `bc59c46` |

**Steps to reproduce**
1. Open the same pending payment in two admin tabs.
2. Approve in one tab and reject in the other.

**Expected:** the second action is refused.
**Actual:** both could succeed, leaving the request in an unclear state. The rejection reason length (300 characters) was also not validated before saving.

**Fix:** approve and reject both use the same atomic "update only if still pending" condition, so a request can never be reviewed twice. The reason length is validated before saving.

**Verification:** approve/reject sequencing tests in `AdminRepositoryTests`.

### BUG-10: More than one approved payment per enrollment under concurrent requests

| Field | Value |
|-------|-------|
| Severity | High |
| Area | `AdminRepository` |
| Fixed in | `cbe6373` |

**Steps to reproduce**
1. Two pending payment requests exist for the same student and course.
2. Approve both at the same time.

**Expected:** only one approved payment per enrollment.
**Actual:** both approvals could pass the check at the same time.

**Fix:** the repository enforces one approved payment per enrollment, including under concurrent requests.

**Verification:** new `PaymentConcurrencyTests` send concurrent requests. `SqlServerPaymentConcurrencyTests` repeat the check on SQL Server and run only when `EDU_PLATFORM_TEST_SQLSERVER` is set.

### BUG-12: Students could be asked to pay with no payment destination configured

| Field | Value |
|-------|-------|
| Severity | Medium |
| Area | Student payment request |
| Fixed in | `4a01a98` |

**Steps to reproduce**
1. Run the app with no payment destination configured.
2. As a student, open the payment page and submit.

**Expected:** the student is told payment is not available.
**Actual:** the form accepted a payment to an unspecified account.

**Fix:** submission is blocked with a clear message, and the payment form lists only configured destinations.

**Verification:** checked at runtime with headless-browser screenshots (payment page and list).

### BUG-15: Subscribe button active with no payment destination (error loop)

| Field | Value |
|-------|-------|
| Severity | Medium |
| Area | Course details view |
| Fixed in | `16be292` |

**Steps to reproduce**
1. With no payment destination configured, open a course as a student and click subscribe.

**Expected:** the student cannot start a request that cannot finish.
**Actual:** the button was active and led to an error each time.

**Fix:** the course page shows a disabled "unavailable" button instead of the subscribe button.

**Verification:** checked at runtime (disabled button).

---

## Accounts and admin

### BUG-08: Duplicate phone numbers allowed, and no length limit

| Field | Value |
|-------|-------|
| Severity | Medium |
| Area | Register, create teacher, create parent, edit student |
| Fixed in | `bc59c46` |

**Steps to reproduce**
1. Register two accounts with the same phone number.

**Expected:** the second registration is refused with a clear message.
**Actual:** both were accepted. The column had no length limit, so it could not be indexed.

**Fix:** the phone number is limited to 450 characters, with a filtered unique index. All four screens trim and check the phone, and a race on the unique index becomes a friendly error. An empty teacher phone is stored as null.

**Verification:** phone uniqueness tests. Before updating an existing database, run these two checks; both must return no rows:

```sql
SELECT Id, PhoneNumber, LEN(PhoneNumber) AS L FROM AspNetUsers WHERE LEN(PhoneNumber) > 450;
SELECT PhoneNumber, COUNT(*) FROM AspNetUsers WHERE PhoneNumber IS NOT NULL GROUP BY PhoneNumber HAVING COUNT(*) > 1;
```

### BUG-09: Admin dashboard counts inconsistent and slow

| Field | Value |
|-------|-------|
| Severity | Low |
| Area | Admin dashboard |
| Fixed in | `bc59c46` |

**Expected:** counts agree with the lists, and the page loads quickly.
**Actual:** active-user counts were calculated in different ways, and the full list of pending requests was loaded just to count it.

**Fix:** consistent active-user counts, a count query instead of loading the list, and the "recent pending" limit applied in the database.

**Verification:** manual check of the dashboard.

### BUG-13: PDF receipts did not display in the admin receipt window

| Field | Value |
|-------|-------|
| Severity | Low |
| Area | Admin payments |
| Fixed in | `4a01a98` |

**Steps to reproduce**
1. A student uploads a PDF receipt.
2. The admin opens the receipt window.

**Expected:** the admin can read the receipt.
**Actual:** the window used an `<img>` tag, which cannot render a PDF, so the admin saw a broken image.

**Fix:** PDF receipts open through a link. Image receipts still show in the window.

**Verification:** checked at runtime with an image receipt and a PDF receipt. Access to a receipt from another role is denied.

---

## Parent dashboard, notifications and UI

### BUG-11: Parent saw exam attempts that were not fully graded

| Field | Value |
|-------|-------|
| Severity | Medium |
| Area | Parent dashboard |
| Fixed in | `4a01a98` |

**Steps to reproduce**
1. A student submits an exam that has essay questions.
2. Before the teacher grades the essays, the parent opens the child's page.

**Expected:** no score until grading is complete.
**Actual:** the attempt appeared with an incomplete score, because the total is empty until essays are graded.

**Fix:** the parent sees only fully graded attempts (`AttemptStatus.Graded`) of published exams. Attempts waiting for grading show "قيد التصحيح" with no score.

**Verification:** checked at runtime on the parent pages.

### BUG-14: Exam score shown reversed in Arabic (RTL) pages

| Field | Value |
|-------|-------|
| Severity | Low |
| Area | Parent dashboard view |
| Fixed in | `16be292` |

**Steps to reproduce**
1. Open a child's graded exam as a parent (RTL layout).

**Expected:** "7 / 10".
**Actual:** the right-to-left layout displayed it as "10 / 7".

**Fix:** the score is wrapped with `dir="ltr"` isolation and an Arabic label.

**Verification:** screenshot pixels compared after the change.

### BUG-16: Opening the notifications page changed data through a GET request

| Field | Value |
|-------|-------|
| Severity | Medium |
| Area | `NotificationsController` |
| Fixed in | `16be292` |

**Steps to reproduce**
1. Have unread notifications.
2. Open the notifications page.

**Expected:** a GET request only reads data.
**Actual:** the page marked notifications as read when loaded, so a link preview or a prefetch could clear them, and a state change had no antiforgery protection.

**Fix:** marking as read is a POST with antiforgery validation, sent by the page after it opens.

**Verification:** checked at runtime that the notification badge clears after the POST flow. Mobile layout (390 px) was checked in the same pass.
