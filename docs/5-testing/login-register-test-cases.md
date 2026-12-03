# Test Cases: Register, Login, Roles and Change Password

Covers: FR-01 (register), FR-02 (login/logout), FR-03 (role restriction), FR-28 (pending accounts),
FR-30 (phone rules), FR-31 (deleted student), FR-33 (change password).

> Password rule (ASP.NET Identity settings in `Program.cs`): at least 6 characters, at least one digit and
> at least one lowercase letter. Uppercase and symbols are not required.
> Lockout uses the ASP.NET Identity defaults (5 failed attempts, then a short lock).

**Precondition:** the app is running and an admin account exists. For the role tests, one approved account of each
role exists: Student, Parent, Teacher, Admin.

## Register (FR-01, FR-30)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-L01 | Valid registration | Open Register, fill name, a new email, phone `01012345678`, a different parent phone `01112345678`, password `abc123`, same confirmation, submit | Redirect to Login with the message that the account is waiting for admin approval; the new account appears in Admin > Pending accounts | |
| TC-L02 | Account stays inactive | After TC-L01, try to log in with the new account | Login refused with the "waiting for approval or suspended" message (FR-28) | |
| TC-L03 | All fields required | Submit the form empty, then with one field missing each time | A validation message under each missing field; nothing saved | |
| TC-L04 | Email format | Enter `abc`, `abc@`, `abc@x` as the email | Message that the email format is wrong | |
| TC-L05 | Phone format refused | Student phone: `123`, `0101234567`, `+201012345678`, `01312345678`, `0101234567a` | Message "رقم الهاتف غير صحيح"; nothing saved | |
| TC-L06 | Phone prefixes accepted | Student phone `01012345678`, `01112345678`, `01212345678`, `01512345678` (one registration each) | All accepted | |
| TC-L07 | Parent phone format | Enter an invalid parent phone (same cases as TC-L05) | Same validation message under the parent phone field | |
| TC-L08 | Parent phone must differ | Use the same number for the student and the parent | Message that the parent number must differ from the student number | |
| TC-L09 | Duplicate phone | Register with a phone number that already belongs to another account | Message "رقم الهاتف مسجل بالفعل"; no second account | |
| TC-L10 | Duplicate email | Register with an email that already exists | An error message is shown; no second account | |
| TC-L11 | Password too short | Password `ab12` | Refused (at least 6 characters) | |
| TC-L12 | Password without a digit | Password `abcdef` | Refused with a message about the missing digit | |
| TC-L13 | Password without a lowercase letter | Password `123456` | Refused with a message about the missing lowercase letter | |
| TC-L14 | Confirmation must match | Confirmation different from the password | Message that the passwords do not match | |
| TC-L15 | Only students can register | Look at the Register form and try posting a `role` field with the browser tools | No role choice exists; the new account is a Student | |

## Login and logout (FR-02, FR-28, FR-31)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-L16 | Student login | Log in as an approved student | Opens "Courses" (`/StudentCourses`) | |
| TC-L17 | Parent login | Log in as an approved parent | Opens the parent page (`/Parent`) | |
| TC-L18 | Teacher login | Log in as a teacher | Opens "My courses" (`/TeacherCourses`) | |
| TC-L19 | Admin login | Log in as the admin | Opens the admin dashboard (`/Admin`) | |
| TC-L20 | Wrong password | Valid email, wrong password | Generic message "البريد الإلكتروني أو كلمة المرور غير صحيحة" | |
| TC-L21 | Unknown email | An email that does not exist | The same generic message as TC-L20 (nothing reveals whether the email exists) | |
| TC-L22 | Pending account, wrong password | Pending student email with a wrong password | The generic message, not the "waiting for approval" message (BUG-02) | |
| TC-L23 | Pending account, correct password | Pending student email with the right password | "Waiting for approval or suspended" message; not logged in | |
| TC-L24 | Suspended account | Admin suspends a student, the student logs in | Same "waiting for approval or suspended" message | |
| TC-L25 | Deleted student | Admin deletes a student, the student logs in with the right password | Login refused with the same message (FR-31) | |
| TC-L26 | Lockout after many failures | Enter a wrong password repeatedly for the same email | After the limit, the message that the account is temporarily locked; a correct password is refused until the lock ends (BUG-01) | |
| TC-L27 | Return address | Open a protected page while logged out, log in | After login, the browser goes back to that page | |
| TC-L28 | External return address | Open `/Account/Login?returnUrl=https://example.com`, log in | Not redirected to the other site; the user lands on the home page of their role | |
| TC-L29 | Logout | Click logout | Back on the home page; the navigation shows the login link | |
| TC-L30 | After logout | After TC-L29, open a protected page, then press the browser Back button | The login page appears; no private data is shown | |
| TC-L31 | Antiforgery token | Send the login form again without the hidden token (browser tools) | Request refused (400) | |

## Roles and protected pages (FR-03)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-L32 | Logged-out access | Without logging in, open `/Admin`, `/StudentCourses`, `/Parent`, `/Exams/MyExams`, `/Notifications` | Each redirects to the login page (BUG-04) | |
| TC-L33 | Public pages | Without logging in, open the home page, Login and Register | They open normally | |
| TC-L34 | Student vs admin pages | Log in as a student, open `/Admin` and `/Exams/MyExams` | Access denied page | |
| TC-L35 | Teacher vs other roles | Log in as a teacher, open `/Admin`, `/StudentExams/Available`, `/Parent` | Access denied page | |
| TC-L36 | Parent vs other roles | Log in as a parent, open `/StudentCourses`, `/Exams/MyExams`, `/Admin` | Access denied page | |
| TC-L37 | Admin vs other roles | Log in as the admin, open `/StudentExams/Available` and `/Exams/MyExams` | Access denied page | |

## Change password (FR-33)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-L38 | Valid change | Open Change password (`/Profile/ChangePassword`), enter the current password and a valid new one twice | "تم تغيير كلمة المرور بنجاح"; the user stays logged in | |
| TC-L39 | New password works | Log out, log in with the new password; then try the old one | The new password works; the old one is refused | |
| TC-L40 | Wrong current password | Enter a wrong current password | Message that the current password is wrong; password unchanged | |
| TC-L41 | New password rules | Try `ab12`, `abcdef`, `123456` as the new password | Each refused with its own message (length, digit, lowercase) | |
| TC-L42 | Confirmation must match | New password and confirmation different | Message that the two passwords do not match | |
| TC-L43 | Every role | Repeat TC-L38 as student, parent, teacher and admin | Works for all four roles | |
| TC-L44 | Logged out | Open `/Profile/ChangePassword` without logging in | Redirects to the login page | |
