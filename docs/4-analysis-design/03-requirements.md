# 3. Functional & Non-Functional Requirements

## 3.1 Functional Requirements

### Authentication & Users
| ID | Requirement |
|----|-------------|
| FR-01 | The system shall allow Students to register with name, email, own phone number, parent phone number and password. |
| FR-02 | The system shall allow all users to log in and log out. |
| FR-03 | The system shall restrict each page and action by role (Admin, Teacher, Student, Parent). |
| FR-04 | The admin shall create and edit teacher accounts, and view, search, edit, suspend / activate, delete (soft) and restore student accounts. |
| FR-05 | The admin shall create parent accounts and link each parent to one or more students, and can unlink students and suspend / activate parents. |
| FR-28 | New Student accounts shall stay inactive until an admin approves them; inactive accounts cannot log in. |
| FR-29 | The admin shall review pending registrations and approve or reject them; the approval time is recorded. |
| FR-30 | Phone numbers shall follow the Egyptian mobile format (01xxxxxxxxx), a phone number cannot belong to two accounts, and the parent phone shall differ from the student phone. |
| FR-31 | A deleted student shall be hidden and unable to log in while payments, progress and grades are kept; the admin can restore the account, which returns as suspended. |
| FR-33 | Every logged-in user shall be able to change their own password. |

### Courses & Lessons
| ID | Requirement |
|----|-------------|
| FR-06 | A teacher shall create, edit and delete their own courses (title, description, price, thumbnail). |
| FR-07 | A teacher shall publish / unpublish a course. |
| FR-08 | A teacher shall add, edit, delete and reorder lessons with a video link. |
| FR-09 | The admin shall view, hide or delete any course. |
| FR-10 | Students shall browse and search published courses. |

### Payment & Enrollment
| ID | Requirement |
|----|-------------|
| FR-11 | A student shall submit an enrollment request for a course by choosing a payment method (InstaPay or Vodafone Cash) and entering the transaction number (and optionally the sender phone number) and uploading a receipt image. |
| FR-12 | The system shall store the course price at the time of the request. |
| FR-13 | The admin shall view pending requests with student, course, price, method and receipt image. |
| FR-14 | The admin shall approve or reject a request (a reason is required for rejection). |
| FR-15 | On approval, the system shall create an enrollment and give the student access to the course. |
| FR-32 | The system shall reject a transaction number that was already used with the same payment method. |
| FR-16 | A student shall see the status of their requests (Pending / Approved / Rejected). |

### Learning
| ID | Requirement |
|----|-------------|
| FR-17 | An enrolled student shall watch the course lessons. |
| FR-18 | The system shall record which lessons each student has completed. |

### Exams & Grades
| ID | Requirement |
|----|-------------|
| FR-19 | A teacher shall create exams with MCQ and essay questions and per-question marks. |
| FR-20 | An enrolled student shall take a published exam within the time limit. |
| FR-21 | The system shall auto-grade MCQ answers on submission. |
| FR-22 | A teacher shall grade essay answers and add feedback. |
| FR-23 | The system shall calculate the total score once all questions are graded. |
| FR-24 | A student shall view their exam grades and feedback. |
| FR-25 | A teacher shall view results of students in their courses. |

### Parent & Reports
| ID | Requirement |
|----|-------------|
| FR-26 | A parent shall view progress (lesson completion) and grades of linked children only. |
| FR-27 | The admin shall view reports: users count, enrollments per course, requests by status, revenue from approved requests. |

### Notifications
| ID | Requirement |
|----|-------------|
| FR-34 | The system shall show in-app notifications to a user (with an unread counter) when their payment request is approved or rejected, and when their exam is graded (students and their linked parents). A user can open and mark only their own notifications as read. |

## 3.2 Non-Functional Requirements

| Category | ID | Requirement |
|----------|----|-------------|
| Performance | NFR-01 | Normal pages respond in under 3 seconds with up to 200 concurrent users. |
| Performance | NFR-02 | Lists (courses, requests, users) are paginated. |
| Security | NFR-03 | Passwords are hashed (ASP.NET Core Identity / PBKDF2), never stored in plain text. |
| Security | NFR-04 | The website uses Cookie authentication (ASP.NET Core Identity) and role-based authorization. |
| Security | NFR-05 | Uploaded receipts accept only image types (jpg, png) up to 5 MB and are renamed on the server; only the Admin and the owner can view them. |
| Security | NFR-06 | All input is validated on the server; EF Core parameterized queries prevent SQL injection. |
| Security | NFR-07 | Communication uses HTTPS. |
| Usability | NFR-08 | Responsive UI that works on mobile and desktop. |
| Usability | NFR-09 | Clear status messages and error messages for every action. |
| Reliability | NFR-10 | Data is persisted in SQL Server with foreign keys; daily database backup. |
| Reliability | NFR-11 | Exam answers are saved on submission so no answer is lost. |
| Maintainability | NFR-12 | Layered architecture, consistent naming, code in Git with feature branches. |
| Compatibility | NFR-13 | Works on the latest versions of Chrome, Edge, Firefox and Safari. |

## 3.3 Constraints & Assumptions
- Payment is **manual** (InstaPay / Vodafone Cash) and verified by the admin; no payment gateway.
- Videos are stored as external links (for example unlisted YouTube); the platform does not host video files.
- One enrollment per student per course.
