# Test Cases: Notifications

Covers: FR-34 (in-app notifications with an unread counter when a payment request is approved or rejected, and when an
exam is graded; a user can open and mark only their own notifications as read).

> Run the automated tests with `dotnet test`. They cover creating a notification, the newest-first order, marking one
> or all as read, the rule that nobody can touch another user's notification, and the payment approve and reject
> messages (see the test plan). The cases below are the manual checks on the real pages.

**Precondition:** the admin account, Student A with a pending payment request (with a receipt) for a paid course,
a parent linked to Student A, a second parent not linked to anyone, and a teacher with an exam that has an essay
question and a submitted attempt by Student A.

## The bell and the counter

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-N01 | Bell for each role | Log in as a student, a teacher and a parent | The bell is in the top menu for each of them | |
| TC-N02 | Admin pages | Log in as the admin | The admin pages use their own menu, which has no bell | |
| TC-N03 | No notifications | Log in as a user with none | The bell has no number; the page shows "لا توجد إشعارات حتى الآن." | |
| TC-N04 | Counter | A user has 3 unread notifications | The bell shows 3 | |
| TC-N05 | Large counter | A user has more than 99 unread | The bell shows "99+" | |
| TC-N06 | Login needed | Open `/Notifications` while logged out | Redirected to the login page | |

## When a notification is created (FR-34)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-N07 | Payment approved | The admin approves Student A's request | Student A gets "تم قبول طلب اشتراكك في كورس «…». يمكنك الآن مشاهدة الدروس."; the bell goes up by one | |
| TC-N08 | Payment rejected | The admin rejects another request with a reason | The student gets "تم رفض طلب اشتراكك في كورس «…». السبب: …" with the reason typed by the admin | |
| TC-N09 | Failed review | Approve a request that was already reviewed (open it in two tabs) | The second action fails with its message and no extra notification is sent | |
| TC-N10 | Exam graded: student | The teacher grades the essay attempt | Student A gets "تم تصحيح امتحان «…»، درجتك X من Y." | |
| TC-N11 | Exam graded: parents | Same grading as TC-N10 | The linked parent gets "تم تصحيح امتحان «…» لـ <student name>، الدرجة X من Y."; the parent who is not linked gets nothing | |
| TC-N12 | Several parents | Link a second parent to Student A and grade another attempt | Each linked parent gets one notification | |
| TC-N13 | Exam graded on submit | Student A submits an exam with only MCQ questions | The exam is graded at once; no notification is created (notifications are sent only when a teacher grades essays) | |
| TC-N14 | Failed grading | Grade an attempt with a score above the marks | Refused; no notification is created | |

## The notifications page

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-N15 | List | Open the page with read and unread notifications | Newest first; unread ones have the "جديد" label and stronger text; read ones are muted; each has a date and time | |
| TC-N16 | Only 50 | A user has more than 50 notifications | Only the latest 50 are listed | |
| TC-N17 | Only my notifications | Compare the lists of Student A and a parent | Each user sees only their own | |
| TC-N18 | Opening the page changes nothing | Open the page and reload it several times | Every unread notification stays unread and the bell number stays the same (BUG-16) | |

## Opening and marking as read

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-N19 | Open a payment notification | Student A clicks the approval notification | It is marked read, the bell goes down by one, and the student lands on "My courses" | |
| TC-N20 | Rejected payment link | Click the rejection notification | Opens "My payments" | |
| TC-N21 | Exam notification links | Student A clicks the grading notification; the parent clicks theirs | The student lands on the exam history; the parent lands on the child's page | |
| TC-N22 | Open a read notification | Click one that is already read | The link still works; nothing breaks | |
| TC-N23 | Mark all as read | Press "تحديد الكل كمقروء" | All turn read, the bell number disappears, and the button is gone | |
| TC-N24 | Button only when needed | Open the page when everything is read | The mark-all button is not shown | |
| TC-N25 | Mark all affects only me | Student A presses mark-all while a parent has unread notifications | The parent's notifications stay unread | |
| TC-N26 | Someone else's notification | Student A posts the open request with the ID of a parent's notification (browser tools) | Not found; the parent's notification stays unread | |
| TC-N27 | Requests are protected | Post the open or mark-all request without the anti-forgery token (browser tools) | The request is refused | |
