# 7.1 User Manual — Educational Platform

**DEPI Track:** Full Stack .NET
**Audience:** end users (students, parents, teachers, admins). No technical knowledge is needed.

The website is in Arabic. Menu names are shown below in English with the Arabic label in brackets.

## 1. Overview

| Role | What you can do |
|------|-----------------|
| Student | Register, browse courses, pay and request enrollment, watch lessons, take exams, see grades |
| Parent | Follow the progress and grades of your linked children |
| Teacher | Create courses, lessons and exams, and grade essay answers |
| Admin | Approve accounts and payments, manage users and courses, view reports |

Every user logs in with email and password. After login, the top menu shows only the pages that belong to your role.

---

## 2. Everyone

### 2.1 Log in and log out
1. Click **Login** (تسجيل الدخول) at the top right.
2. Enter your email and password, then click the login button.
3. To leave, open your name menu at the top and click **Logout**.

If login fails, check that your account has been approved by the admin (students only, see 3.1) and that it is not suspended.

### 2.2 Change your password
1. Open your name menu at the top.
2. Click **Change password** (تغيير كلمة المرور).
3. Enter the current password, then the new one twice, and save.

### 2.3 Notifications
A bell icon with a number shows your unread notifications. Click it to read them. You are notified when:
- your payment request is approved or rejected (student),
- your exam is graded (student and linked parents).

---

## 3. Student

### 3.1 Create an account
1. Click **Register** (إنشاء حساب جديد).
2. Fill in: name, email, your phone number, your parent's phone number, and a password.
3. Phone numbers must be Egyptian mobile numbers (`01xxxxxxxxx`). Your phone and your parent's phone must be different, and a phone number cannot be used by two accounts.
4. Click register.

Your account stays **inactive until the admin approves it**. You can log in only after approval.

### 3.2 Find a course
1. Open **Courses** (الكورسات) in the top menu.
2. Use the search box to find a course by name.
3. Click a course to see its description, price and lessons list.

### 3.3 Subscribe to a paid course
1. Open the course and click the subscribe button.
2. Choose the payment method: **InstaPay** or **Vodafone Cash**.
3. Pay the course price outside the website using the chosen method.
4. Back on the website, enter:
   - **Transaction number** (رقم العملية), required,
   - **The phone number you sent from** (الرقم اللي حولت منه), optional,
   - **Receipt image** (صورة الإيصال), required.
5. Send the request.

Notes:
- The price saved with your request is the price at the time you sent it.
- The same transaction number cannot be used twice with the same payment method.
- Free courses do not need payment.

### 3.4 Follow your payment requests
Open **Subscription requests** (طلبات الاشتراك). Each request shows one status:
- **Pending**: waiting for the admin.
- **Approved**: you are enrolled and the course is open for you.
- **Rejected**: the admin gives a reason. You can submit a new request with the correct data.

### 3.5 Study
1. Open **My courses** (كورساتي).
2. Choose a course, then a lesson, and watch the video.
3. Mark the lesson as completed. Your progress bar updates, and your parent can see it.

### 3.6 Take an exam
1. Open **Exams** (الامتحانات) to see the available exams of your enrolled courses.
2. Open an exam and read its time limit and number of allowed attempts.
3. Click start. A timer runs. Answer multiple-choice questions by choosing one option, and essay questions by typing your answer.
4. Click submit before the time ends.

What happens next:
- Multiple-choice questions are graded **immediately**.
- Essay questions are graded later by the teacher.
- The total score appears after **all** questions are graded, and you receive a notification.

### 3.7 See your grades
Open **My grades** (درجاتي) to see every attempt, the score, and the teacher's feedback.

---

## 4. Parent

Your account is created by the admin and linked to your child (or children). You cannot register yourself.

1. Log in and open **Follow children** (متابعة الأبناء).
2. Choose a child to see:
   - the courses the child is enrolled in and the lesson completion progress,
   - the exam grades.
3. You can only see your own linked children.

You also receive a notification when your child's exam is graded.

---

## 5. Teacher

Your account is created by the admin.

### 5.1 Manage courses
1. Open **My courses** (كورساتي).
2. Click add course. Enter title, description, price and a thumbnail image, then save.
3. Edit or delete only your own courses.
4. Use the publish switch to show or hide a course from students. Unpublished courses are not visible in the catalog.

### 5.2 Manage lessons
1. Open a course and go to its lessons.
2. Add a lesson with a title and a **video link**.
3. Edit or delete a lesson.
4. Change the order with the up and down buttons.

### 5.3 Create an exam
1. Open **Create exam** (إنشاء امتحان).
2. Enter the title, choose the course, set the duration in minutes and the number of allowed attempts (1 to 20).
3. Open **Exams** (الامتحانات), choose the exam and add questions:
   - **Multiple choice**: write the options and mark the correct one.
   - **Essay**: write the question only.
   - Set the marks for each question.
4. Publish the exam when ready. Students can take it only after it is published.

### 5.4 Grade essay answers
1. Open **Pending review** (قيد المراجعة).
2. Open a student attempt, give a mark to each essay answer and write feedback.
3. Save. When all questions of the attempt are graded, the total score is calculated and the student is notified.

### 5.5 Results and leaderboard
Open an exam and click its leaderboard to see the results of the students of your courses.

---

## 6. Admin

Open **Admin panel** (لوحة الإدارة). The side menu has these pages:

| Page | Use |
|------|-----|
| Dashboard (لوحة التحكم) | Quick numbers about the system |
| Receipts (الإيصالات) | Review payment requests |
| Account requests (طلبات الحسابات) | Approve or reject new students |
| Students (الطلاب) | Search, edit, suspend, activate, delete and restore students |
| Teachers (المدرسين) | Create and edit teacher accounts |
| Parents (أولياء الأمور) | Create parents and link them to students |
| Courses (الكورسات) | View, hide or delete any course |
| Reports (التقارير) | Users, enrollments per course, requests by status, revenue |

### 6.1 Approve new students
1. Open **Account requests**.
2. Check the data and click approve or reject. The approval time is saved.

### 6.2 Review payments
1. Open **Receipts**.
2. Each pending request shows the student, course, price, method, transaction number and the receipt image.
3. Compare the receipt with the request.
4. Click **Approve** to enroll the student, or **Reject** and write the reason (the reason is required).

The student is notified in both cases.

### 6.3 Manage users
- **Create a teacher:** Teachers, then add teacher, fill the form and save.
- **Create a parent:** Parents, then add parent. Then link the parent to one or more students. You can unlink a student or suspend the parent at any time.
- **Student actions:** edit data, suspend or activate. A **deleted** student is hidden and cannot log in, but payments, progress and grades are kept. You can restore the student later; the account returns as suspended.

### 6.4 Manage courses
Open **Courses** to see all courses. You can hide a course from the catalog or delete it.

---

## 7. Common questions

| Problem | Solution |
|---------|----------|
| I cannot log in after registering | Wait for the admin to approve your account |
| Registration says the phone is already used | Each phone number can belong to one account only |
| My payment request was rejected | Read the reason, then send a new request with the correct transaction number and a clear receipt |
| I paid but cannot open the course | Check your request status. Access starts as soon as the admin approves it |
| My exam score is not shown | Essay questions are still waiting for the teacher. The total appears after all are graded |
| I cannot start the exam again | You reached the maximum number of attempts set by the teacher |
