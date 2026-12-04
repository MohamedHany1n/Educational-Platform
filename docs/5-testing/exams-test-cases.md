# Test Cases: Exams

Covers: FR-19 (create exams and questions), FR-20 (take an exam), FR-21 (MCQ auto-grading), FR-22 (essay grading),
FR-23 (total score), FR-24 (student results and feedback), and the exam part of FR-26 (parent sees graded attempts).

> There are no automated tests for the exam controllers yet (see the test plan), so every exam rule is checked
> manually with the cases below.

**Precondition:** an approved teacher who owns a published course; a second teacher with another course; two
students enrolled in the first course (Student A, Student B) and one student who is not enrolled (Student C); one
parent linked to Student A. Exam rules used below: MCQ is graded all-or-nothing, an essay with text waits for the
teacher, an essay left empty scores 0.

## Teacher: create an exam (FR-19)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E01 | Create an exam | Teacher > Create exam: title, duration 30, attempts 2, choose the course | "تم إنشاء الامتحان بنجاح."; opens the add-question page; the exam is not published yet | |
| TC-E02 | Required title | Leave the title empty | "عنوان الامتحان مطلوب"; nothing saved | |
| TC-E03 | Duration range | Duration 0, then 301 | "مدة الامتحان يجب أن تكون بين 1 و300 دقيقة" for both; nothing saved | |
| TC-E04 | Attempts range | Attempts 0, then 21 | "عدد المحاولات يجب أن يكون بين 1 و20" for both; nothing saved | |
| TC-E05 | Only own courses | Open the course list in the form | Only the teacher's own courses appear | |
| TC-E06 | Another teacher's course | Send the form with the course ID of the other teacher (browser tools) | "الكورس المختار غير صحيح."; no exam is created | |

## Teacher: questions (FR-19)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E07 | Add an MCQ question | Text, type MCQ, marks 2, four options, one marked correct | "تم إضافة السؤال بنجاح."; the question is listed with 4 options | |
| TC-E08 | MCQ with several correct answers | Mark two options as correct | Saved; the student must later pick exactly two | |
| TC-E09 | Fewer than two options | Fill only one option | "يجب إضافة اختيارين على الأقل."; nothing saved | |
| TC-E10 | No correct answer | Fill options but mark none | "يجب تحديد إجابة صحيحة واحدة على الأقل."; nothing saved | |
| TC-E11 | Correct answer on an empty option | Mark an empty option as correct (browser tools) | "يوجد اختيار صحيح غير صالح."; nothing saved | |
| TC-E12 | Add an essay question | Type essay, marks 5 | Saved with no options | |
| TC-E13 | Question validation | Empty text; marks 0 | "نص السؤال مطلوب" and "درجة السؤال يجب أن تكون أكبر من صفر" | |
| TC-E14 | Blank options are dropped | MCQ with two filled options and two empty | Only the two filled options are saved | |
| TC-E15 | Edit a question | Manage questions > Edit: change text, marks and options | "تم تعديل السؤال بنجاح."; the changes show | |
| TC-E16 | Change the type | Edit an MCQ question and make it an essay | Saved; the old options are removed | |
| TC-E17 | Delete a question | Delete a question | "تم حذف السؤال بنجاح."; it leaves the list | |

## Teacher: publish, edit and delete (FR-19)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E18 | Publish needs questions | Publish an exam that has no questions | "لا يمكن نشر امتحان بدون أسئلة."; stays unpublished | |
| TC-E19 | Publish | Add a question, then publish | "تم نشر الامتحان بنجاح."; Student A sees it under available exams | |
| TC-E20 | Unpublish | Unpublish the exam | "تم إلغاء نشر الامتحان."; it disappears from Student A's list | |
| TC-E21 | Edit exam data | Change title, duration and attempts | "تم تعديل بيانات الامتحان بنجاح."; the list shows the new values | |
| TC-E22 | Edit validation | Duration 0 or empty title | Validation messages as in TC-E02 to TC-E04; nothing saved | |
| TC-E23 | Delete an exam with no attempts | Delete it | "تم حذف الامتحان وجميع أسئلته بنجاح." | |
| TC-E24 | Delete is refused after attempts | Student A starts the exam, then the teacher deletes it | "لا يمكن حذف الامتحان لوجود محاولات طلاب مسجلة عليه."; the exam stays | |

## Teacher: questions are locked after the first attempt

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E25 | Locked page | After Student A starts, open Manage questions | A notice is shown and the add, edit and delete buttons are not offered | |
| TC-E26 | Add is refused | Send the add-question form (browser tools) | "لا يمكن إضافة أسئلة بعد بدء الطلاب للامتحان."; nothing saved | |
| TC-E27 | Edit is refused | Send an edit-question form | "لا يمكن تعديل الأسئلة بعد بدء الطلاب للامتحان."; nothing changed | |
| TC-E28 | Delete is refused | Send a delete-question request | "لا يمكن حذف الأسئلة بعد بدء الطلاب للامتحان."; the question stays | |

## Teacher: access rules

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E29 | Another teacher's exam | The second teacher opens edit, manage questions, leaderboard and grading URLs of the first teacher's exam, and posts publish and delete | Not found for all; nothing changes | |
| TC-E30 | Teachers only | A student opens `/Exams/MyExams`; then log out and open it | The student gets the access denied page; the anonymous visitor goes to login | |

## Teacher: grading essays (FR-22, FR-23)

Setup: an exam with one MCQ (2 marks) and one essay (5 marks). Student A answers both and submits.

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E31 | Pending list | Teacher > Pending grading | The attempt is listed with student, exam, course, attempt number, submit time and the number of essays waiting; oldest first | |
| TC-E32 | Grade an attempt | Open the attempt, give the essay 4 with feedback, save | Back to the pending list with a success message; the attempt leaves the list; the total is the MCQ score plus 4 | |
| TC-E33 | Score above the marks | Score 6 for a 5-mark essay (browser tools if the form blocks it) | Refused ("Invalid score."); nothing saved | |
| TC-E34 | Negative or empty score | Score -1; leave the score empty | Refused; nothing saved | |
| TC-E35 | Long feedback | Feedback longer than 500 characters | Refused ("Feedback is too long."); nothing saved | |
| TC-E36 | All essays are needed | Post the form without one of the essay answers (browser tools) | Refused ("Invalid grading data."); nothing saved | |
| TC-E37 | Graded attempt is closed | Open the grading URL of the same attempt again | Not found; the grade cannot be changed | |
| TC-E38 | MCQ-only attempt | Student submits an exam with only MCQ questions | The attempt never appears in the pending list (it is graded on submit) | |

## Teacher: leaderboard

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E39 | Best score per student | Student A has two graded attempts (3 and 7) | One row for Student A with 7 | |
| TC-E40 | Ties | Two students with 7 and one with 5 | Ranks are 1, 1, 3 | |
| TC-E41 | Only graded attempts | An attempt still waiting for essay grading | That student is not listed until graded | |
| TC-E42 | Page size | Choose 10, 25 and 50; then put another value in the address | The list shows at most that many rows; any other value falls back to 10 | |

## Student: find and start an exam (FR-20)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E43 | Available exams | Student A opens available exams | Only published exams of enrolled courses, each with duration, attempts used and maximum | |
| TC-E44 | Not enrolled | Student C opens the exam details URL | Not found | |
| TC-E45 | Unpublished exam | Student A opens the details URL of an unpublished exam | Not found | |
| TC-E46 | Details page | Open an exam | Shows course, duration, number of questions, total marks and attempts used | |
| TC-E47 | Start | Press Start | A new attempt opens with the questions and a countdown timer | |
| TC-E48 | Double click on Start | Click Start twice quickly | Only one attempt is created | |
| TC-E49 | Continue an open attempt | Close the tab, open the exam and press Start again | The same attempt opens with the saved answers and the remaining time | |
| TC-E50 | Attempts used up | Use all attempts, then press Start | "لقد استنفدت جميع محاولات هذا الامتحان." | |
| TC-E51 | Exam with no questions | Teacher deletes every question of a published exam that has no attempts, then the student presses Start | "لا يمكن بدء امتحان بدون أسئلة." | |
| TC-E52 | Attempt numbers | Finish an attempt and start another | The second attempt is number 2 | |
| TC-E53 | Students only | A teacher opens `/StudentExams/Available`; a visitor who is not logged in does the same | Access denied for the teacher; login page for the visitor | |

## Student: take and submit (FR-20, FR-21)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E54 | Answers are saved while typing | Choose an option and type an essay, then refresh the page | Both answers are still there | |
| TC-E55 | Number of selections | On a question with two correct answers, choose one and submit; then try to choose three | Submit asks for all answers; a third selection is refused | |
| TC-E56 | Unanswered questions | Submit with one question empty | "لا يمكن تسليم الامتحان قبل الإجابة عن جميع الأسئلة."; back to the exam; saved answers kept | |
| TC-E57 | MCQ auto-grade | Answer every MCQ correctly and submit | The attempt is graded at once with full marks in the history | |
| TC-E58 | All or nothing | On a two-correct question pick one correct and one wrong option | That question scores 0 | |
| TC-E59 | Essay waits | Submit an exam with a written essay | Status is submitted and the score is not shown until the teacher grades | |
| TC-E60 | Empty essay at timeout | Leave an essay empty and let the time run out | The essay scores 0 and the attempt is graded without waiting | |
| TC-E61 | Time runs out | Let the timer reach zero | The attempt is submitted with the saved answers: "انتهى وقت الامتحان وتم تسليم إجاباتك المحفوظة."; unanswered questions do not block it | |
| TC-E62 | Open after expiry | Close the tab, wait until the time is over, then open the attempt URL | The attempt is submitted and the student goes back to available exams | |
| TC-E63 | Submit twice | Submit, press Back and submit again | Refused ("This attempt has already been submitted."); the score does not change | |
| TC-E64 | Another student's attempt | Student B opens the take and details URLs of Student A's attempt | Not found | |

## Student and parent: results (FR-24, FR-26)

| ID | Test | Steps | Expected result | Status |
|----|------|-------|-----------------|--------|
| TC-E65 | History | Student A opens the exam history | Every attempt with exam, course, attempt number, dates, status and score out of the total marks | |
| TC-E66 | Attempt details | Open a graded attempt | Shows the chosen options, the essay text, the score of each question and the teacher feedback | |
| TC-E67 | Score is readable in Arabic pages | Open the history on an Arabic page | The score reads "4 من 7" in the right order (BUG-14) | |
| TC-E68 | Parent sees graded attempts only | The parent opens the child's page while one attempt waits for grading | The waiting attempt is not shown; the graded ones are (BUG-11) | |
