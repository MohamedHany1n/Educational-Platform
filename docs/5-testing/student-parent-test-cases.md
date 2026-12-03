# Test Cases: Student Courses, Learning Progress and Parent Dashboard

Covers: course catalog, payment request (receipt upload), My Courses, lesson progress, parent dashboard.

> Run the automated tests with `dotnet test`. The SQL Server provider tests only run when the
> `EDU_PLATFORM_TEST_SQLSERVER` environment variable is set (see `SqlServerPaymentConcurrencyTests.cs`).
> Apply the new migration first on a real database: `dotnet ef database update`.

**Precondition:** an admin, a teacher with a published course that has at least 3 lessons, an approved student
account, and an approved parent account linked to that student (Admin > Parents).

## Catalog and payment request

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-S01 | Catalog shows published courses only | Log in as the student, open "Courses" | Only published courses appear; drafts do not | |
| TC-S02 | Course details hide videos | Open a course the student is not enrolled in | Lesson titles show; no video links appear anywhere | |
| TC-S03 | Unpublished course | Open `/StudentCourses/Details/{id}` of a draft course | 404 Not Found | |
| TC-S04 | Valid payment request | Subscribe: choose method, enter a transaction number, upload a JPG under 5 MB | Success message; request is listed as "Pending"; the course card shows "Pending" | |
| TC-S05 | Admin sees the request | Log in as admin, open Receipts, open the receipt window | The request is there with the correct amount (= course price) and the receipt image shows (served by `Admin/Receipt/{id}`) | |
| TC-S06 | All fields required | Submit with no method, no transaction number, no sender number or no image | Validation errors, nothing saved | |
| TC-S06a | Sender number is required and checked | Leave "الرقم اللي حولت منه" empty, then try `123`, `+201012345678`, `01312345678` (with InstaPay and with Vodafone Cash) | Always refused with a message; only an Egyptian mobile like `01012345678` is accepted | |
| TC-S06b | Admin sees what to check | Admin > Receipts > open the receipt window | Above the image: course name, required amount (the course price), method, transaction number and the sender's number | |
| TC-S07 | Fake image | Rename a `.txt` or `.exe` file to `.jpg` and upload it | Error message, nothing saved | |
| TC-S08 | Large image | Upload an image over 5 MB | Error message, nothing saved | |
| TC-S09 | Duplicate transaction number | Submit the same number (in any letter case) and method again, with any student | Error message "already used"; no extra file stays in `PrivateStorage/payments` | |
| TC-S10 | Second request while pending | Open Subscribe again for the same course | The page says a request is already pending; no form | |
| TC-S11 | Already enrolled | After the admin approves, open Subscribe for that course | The page says the student is already enrolled; no form | |
| TC-S12 | Rejected request | Admin rejects with a reason | "My payment requests" shows the reason; the student can send a new request | |
| TC-S13 | Amount cannot be changed | Edit the page in the browser (add an `Amount` field) and submit | The saved amount is still the course price | |
| TC-S14 | Role restriction | Log in as a parent and open `/StudentCourses` | Access denied | |

## My Courses and progress

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-S15 | My Courses lists enrolled courses only | Open "My courses" | Only approved courses, each with a progress bar | |
| TC-S16 | Open the course | Click "Start" | The first lesson opens with the video | |
| TC-S17 | YouTube link embeds | Teacher adds a `https://www.youtube.com/watch?v=...` lesson | The video plays inside the page | |
| TC-S18 | Other link | Teacher adds a non-YouTube `https://...` link | A link "open video" is shown instead of a player | |
| TC-S19 | Complete a lesson | Click "Lesson completed" | Check mark appears; percent = completed / total x 100 (1 of 3 = 33%) | |
| TC-S20 | Undo | Click the completed button again | Check mark disappears; percent goes down | |
| TC-S21 | Double click | Double-click "Lesson completed" fast | No error page; the lesson is simply completed once | |
| TC-S22 | Not enrolled | Open `/StudentLearning/Learn/{courseId}` of a course the student did not buy | 404 Not Found | |
| TC-S23 | Another course's lesson | Use a lesson id from a different course in the URL | 404 Not Found | |
| TC-S24 | Forged completion | Post `SetCompleted` for a lesson of a course the student did not buy | 404 Not Found; no progress row is created | |

## Parent dashboard

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-P01 | Children list | Log in as the parent | Only the linked children appear | |
| TC-P02 | Child report | Open a child's report | Courses with progress %, and exam results (score / max) | |
| TC-P03 | Ungraded exam | Child submits an essay exam not yet graded | Status "Awaiting grading", no score shown | |
| TC-P04 | Not linked child | Change the id in `/Parent/Child/{id}` to another student | 404 Not Found | |
| TC-P05 | Unlinked after removal | Admin removes the link, parent reloads the report | 404 Not Found | |
| TC-P06 | No children | Parent with no links | Message "no student linked" | |
| TC-P07 | Role restriction | Log in as a student and open `/Parent` | Access denied | |

## Free courses

Precondition: a published course with price 0.

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-F01 | Free course label | Open the catalog and the course page | The price shows "مجاني" and the button is "اشترك مجاناً" (no payment form) | |
| TC-F02 | Join directly | Click "اشترك مجاناً" | Redirect to "كورساتي"; the course is there at once; no payment request exists; nothing appears in Admin > Receipts | |
| TC-F03 | Lessons open | Open the course from "كورساتي" | Lessons and videos open; progress works as in a paid course | |
| TC-F04 | Double click | Double-click "اشترك مجاناً" fast | No error page; the student is enrolled once | |
| TC-F05 | Join twice | Click join again from another tab | Message "already enrolled"; still one enrollment | |
| TC-F06 | Payment page of a free course | Open `/StudentCourses/Subscribe/{id}` of the free course | Redirected to the course page; no payment form | |
| TC-F07 | Paid course cannot be joined free | POST `/StudentCourses/EnrollFree/{id}` for a paid course (browser dev tools or a script) | Refused with an error message; no enrollment is created | |
| TC-F08 | Draft free course | POST `EnrollFree` for an unpublished free course | Not available; no enrollment | |
| TC-F09 | Teacher changes the price | Teacher changes a course from free to paid | New students must pay; students already enrolled keep access | |
| TC-F10 | Admin screens | Open Admin student details for a free-course student | The course appears in the student's courses with progress; no error because there is no payment | |

## Receipt protection

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-R01 | Stored privately | Submit a request, then look at the server folders | The image is in `PrivateStorage/payments/` (random name). `wwwroot/uploads/payments` does not exist | |
| TC-R02 | No direct address | Try `/uploads/payments/{name}`, `/PrivateStorage/payments/{name}`, `/payments/{name}` | All return 404 | |
| TC-R03 | Admin can see it | Log in as admin and open Receipts | The image shows. Response headers: `Cache-Control: private, no-store`, `X-Content-Type-Options: nosniff` | |
| TC-R04 | Anonymous | Open `/Admin/Receipt/{id}` logged out | Redirected to login; no image | |
| TC-R05 | Other roles | Open `/Admin/Receipt/{id}` as Student, Teacher and Parent | Access denied; no image | |
| TC-R06 | The student cannot view it back | As the student, look for any link to the receipt | There is none, and `/Admin/Receipt/{id}` is denied | |
| TC-R07 | Unknown id | As admin, open `/Admin/Receipt/999999` | 404 | |
| TC-R08 | Path tricks | Try `/Admin/Receipt/../..` style addresses and non-numeric ids as admin | 404 or 400; no file outside the receipts folder is ever returned | |
| TC-R09 | Fake image | Upload a `.exe` / `.html` / `.svg` renamed to `.jpg` | Refused; nothing stored | |
| TC-R10 | Real type wins | Upload a real PNG renamed `.jpg` | Accepted; stored as `.png` and shown correctly | |
| TC-R11 | Cleanup on failure | Cause a duplicate transaction number | The request is refused and no orphan file stays in `PrivateStorage/payments` | |
| TC-R12 | Source control | Run `git status` after uploading a receipt | `PrivateStorage/` is ignored by git | |

## Duplicate subscriptions (database level)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-D01 | One pending per course | Send a request, then try another for the same course | Refused: a request is already pending | |
| TC-D02 | Two tabs at once | Open the Subscribe form in two tabs with different transaction numbers and submit both within a second | Exactly one request is saved; the other shows "already pending"; no orphan receipt file | |
| TC-D03 | Different course | Send a pending request for a second course | Accepted | |
| TC-D04 | After rejection | Admin rejects, student sends a new request | Accepted (rejected requests do not block) | |
| TC-D05 | After approval | Admin approves; try the Subscribe page again | "Already enrolled", no form | |
| TC-D06 | Index exists | In SQL Server: `SELECT name, filter_definition FROM sys.indexes WHERE name = 'IX_PaymentRequests_StudentId_CourseId_Pending'` | One row with filter `([Status]='Pending')` | |
| TC-D07 | Direct insert | In SQL Server, insert two Pending rows for the same student and course by hand | The second INSERT fails with error 2601 | |
| TC-D08 | Migration on old data | Before applying the migration, create two Pending rows for the same student and course; apply the migration | Migration succeeds; the older request stays Pending, the newer one becomes Rejected with the reason "طلب مكرر" | |
| TC-D09 | Free enrollment column | After the migration: `SELECT is_nullable FROM sys.columns WHERE object_id = OBJECT_ID('Enrollments') AND name = 'PaymentRequestId'` | 1 (nullable) | |
| TC-D10 | Admin approval still works | Approve a normal paid request | Enrollment is created with the payment request id; course appears in "كورساتي" | |
