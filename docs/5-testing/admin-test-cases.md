# Test Cases: Admin

Covers: FR-04 (teachers and students), FR-05 (parents), FR-09 (courses), FR-13 to FR-15 (payment review),
FR-27 (reports), FR-28 to FR-31 (pending accounts, phones, deleted students).

> Run the automated tests with `dotnet test`. They cover the payment review rules, course hide/delete and the
> report queries (see the test plan). The cases below are the manual checks on the real pages.

**Precondition:** logged in as the admin. Test data: one pending student registration, one approved student, one
teacher with a published course, one parent account, and one pending payment request with a receipt.

## Dashboard

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A01 | Dashboard numbers | Open the dashboard | Shows active teachers, active students, courses, pending payments and approved revenue | |
| TC-A02 | Only active users are counted | Suspend a student, delete another, reload the dashboard | The student count drops by two; suspended and deleted students are not counted | |
| TC-A03 | Recent pending payments | Have more than 5 pending requests, open the dashboard | At most 5 recent pending requests are listed; the pending counter shows the real total | |
| TC-A04 | Menu links | Click every item in the admin menu | Payments, Pending accounts, Students, Teachers, Parents, Courses and Reports all open | |
| TC-A05 | Admin only | Log in as a student, teacher or parent and open `/Admin` | Access denied page | |

## Pending accounts (FR-28, FR-29)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A06 | Pending list | A student registers, then open Pending accounts | The student is listed with name, email and phones | |
| TC-A07 | Approve | Approve the student | Success message; the student leaves the list; the student can log in | |
| TC-A08 | Reject | Reject another pending student | Success message; the request is deleted and that email can register again | |
| TC-A09 | Approved time is kept | Approve a student, then suspend the account | The student does not return to the pending list; the status is "suspended" | |
| TC-A10 | Only pending accounts | Send an approve or reject request for the ID of a teacher, an admin or an active student (browser tools) | Refused with "هذا الحساب ليس طلب تسجيل في الانتظار"; nothing changes (BUG-05) | |
| TC-A11 | Unknown account | Approve an ID that does not exist | Message that the account does not exist | |

## Teachers (FR-04)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A12 | Create a teacher | Teachers > Create: name, new email, phone (optional), password `abc123` | Success message; the teacher is listed | |
| TC-A13 | Teacher can log in | Log out and log in as the new teacher | Opens "My courses" | |
| TC-A14 | Phone is optional | Create a teacher with no phone | Created; two teachers without a phone do not conflict | |
| TC-A15 | Required fields | Leave the name, the email or the password empty | A validation message for each; nothing saved | |
| TC-A16 | Short password | Password `ab1` | Refused (at least 6 characters) | |
| TC-A17 | Duplicate email | Use an email that already exists | Message "هذا البريد الإلكتروني مستخدم بالفعل" | |
| TC-A18 | Duplicate phone | Use a phone that belongs to another account | Message "رقم الهاتف مسجل بالفعل لحساب آخر" | |
| TC-A19 | Suspend a teacher | Click suspend on a teacher | Success message; the status changes; the teacher cannot log in | |
| TC-A20 | Activate a teacher | Click activate on the suspended teacher | The teacher can log in again | |

## Students (FR-04, FR-30, FR-31)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A21 | Student list | Open Students | Students are listed 15 per page with paging links | |
| TC-A22 | Search | Search by part of a name, an email and a phone number | Only matching students appear | |
| TC-A23 | Status filter | Use the filters: active, pending, suspended, deleted | Each filter shows only students in that state | |
| TC-A24 | Student details | Open a student | Shows account data and status, linked parents, courses with progress, exam results and payment requests | |
| TC-A25 | Edit a student | Change the name, email and phones with valid values | Success message; the new values show in the details page | |
| TC-A26 | Edit validations | Try an invalid phone, the same number for student and parent, an email or phone used by another account | Each refused with its own message; nothing saved | |
| TC-A27 | Suspend a student | Click suspend on an active student | Success message; the student cannot log in | |
| TC-A28 | Activate a student | Click activate on the suspended student | The student can log in again | |
| TC-A29 | Pending student cannot be toggled | Try to activate a pending student from the student page | Refused with a message to use Pending accounts | |
| TC-A30 | Delete (soft) | Delete a student who has a payment and a progress record | The student leaves the normal list and cannot log in; the payment and progress still exist (visible in the deleted filter and in Payments) | |
| TC-A31 | Restore | Restore the deleted student | The student returns as **suspended**; the message says to activate the account | |
| TC-A32 | Deleted student is hidden from parents | Delete a linked student | The parent no longer sees that child | |

## Parents (FR-05)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A33 | Create a parent | Parents > Create: name, email, phone `01xxxxxxxxx`, password | Success message; the parent is listed | |
| TC-A34 | Create from a student | Open "create parent" from a student's page | The form shows that student; the new parent is linked to him | |
| TC-A35 | Required fields and phone format | Leave fields empty, then use an invalid phone | Validation messages; nothing saved | |
| TC-A36 | Duplicates | Use an email or phone that already exists | "Email already used" or "phone already registered" message | |
| TC-A37 | Link a student | In Parent details, link another student | Success message; the student shows under the parent | |
| TC-A38 | Link twice | Link the same student again | Message that the student is already linked | |
| TC-A39 | Several children | Link two students to one parent | The parent sees both children | |
| TC-A40 | Unlink | Unlink a student | Success message; the parent no longer sees that child | |
| TC-A41 | Suspend and activate a parent | Suspend, then try to log in as that parent; then activate | Login refused while suspended; works after activation | |

## Courses (FR-09)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A42 | All courses | Open Courses | Every course is listed with its teacher and counts | |
| TC-A43 | Hide a course | Hide a published course | Message that the course is hidden; it disappears from the student catalog and its details page | |
| TC-A44 | Show again | Show the course again | It returns to the student catalog | |
| TC-A45 | Enrolled student keeps access | Hide a course that has an enrolled student | The enrolled student can still open the lessons from "My courses" | |
| TC-A46 | Delete an empty course | Delete a course with no enrollments, receipts or exams | Course removed | |
| TC-A47 | Delete is refused | Delete a course with an enrollment, a receipt or an exam | Message that it cannot be deleted and the admin should hide it instead; the course stays | |

## Payment requests (FR-13, FR-14, FR-15, FR-32)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A48 | Filter by status | Open Payments, click Pending, Approved, Rejected | Each shows only requests with that status | |
| TC-A49 | Review window | Open the receipt window of a pending request | Shows course, required amount (course price), method, transaction number, sender number and the receipt | |
| TC-A50 | Image and PDF receipts | Open one request with an image receipt and one with a PDF | The image shows in the window; the PDF opens through a link (BUG-13) | |
| TC-A51 | Receipt is private | Open `/Admin/Receipt/{id}` as a student, as a parent and logged out | Access denied or login page; never the file | |
| TC-A52 | Approve | Approve a pending request | Success message; the student is enrolled and sees the course in "My courses"; the student gets a notification | |
| TC-A53 | Reject with a reason | Reject with a short reason | The request shows "Rejected"; the student sees the reason in "My payment requests" and gets a notification | |
| TC-A54 | Reason is required | Reject with an empty reason, then with only spaces | Refused with a message; the request stays pending | |
| TC-A55 | Reason length | Reject with a reason longer than 300 characters | Refused with "الحد الأقصى 300 حرف"; the request stays pending | |
| TC-A56 | Reviewed only once | Open the same pending request in two tabs; approve in one, reject in the other | The second action is refused; the status is not changed again (BUG-07) | |
| TC-A57 | Approve twice | Approve the same request twice (second tab) | One enrollment only | |
| TC-A58 | One approval per course | Two pending requests of the same student for the same course; approve both | The first is approved and the student is enrolled once; the second stays pending (BUG-10) | |
| TC-A59 | Revenue | Approve a request, open the dashboard and Reports | Approved revenue increases by the course price; rejected and pending requests are not counted | |

## Reports (FR-27)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-A60 | User counts | Open Reports | Teachers, students and parents totals match the lists (deleted users not counted) | |
| TC-A61 | Requests by status | Compare with the Payments page | Pending, Approved and Rejected counts match | |
| TC-A62 | Course table | Open the course table in Reports | Each course shows its enrollments and revenue from approved requests only | |
| TC-A63 | Admin only | Open `/Admin/Reports` as a teacher | Access denied page | |
