# API Documentation

> This project is a **server-side ASP.NET Core MVC** application. It does not expose a separate REST/JSON API.
> Every endpoint below is a controller action that returns an HTML page (Razor view), a redirect, or a file.
> The list was extracted from the controllers in `src/EducationalPlatform.Web/Controllers`.

## 1. General rules

| Topic | Rule |
|-------|------|
| Routing | Conventional routing from `Program.cs`: `/{controller}/{action}/{id?}`. The default page is `/Home/Index`. |
| Authentication | ASP.NET Core Identity with a cookie. Sign in at `/Account/Login`. |
| Authorization | Every action needs a signed-in user unless it is marked `Anonymous`. Role-restricted controllers allow only their role. |
| Not signed in | The server redirects (302) to `/Account/Login`. |
| Wrong role | The server redirects (302) to `/Account/AccessDenied`. |
| Forms (POST) | Every POST action validates an anti-forgery token (`ValidateAntiForgeryToken`). A request without the token is rejected with 400. |
| Success | `GET` returns 200 with an HTML page. `POST` normally redirects (302) to the next page and shows a status message. |
| Missing item | A record that does not exist, or that the user is not allowed to see, usually returns 404. |
| Roles | `Admin`, `Teacher`, `Student`, `Parent`. |

In the tables, **Parameters** are values taken from the route (`id`), the query string, or the submitted form (`model` means the form fields of that page).

## 2. Endpoints

### 2.1 Account (sign in, register, sign out)

Access: Anonymous

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/Account/Login` | returnUrl | Anonymous | Show the form: login |
| POST | `/Account/Login` | model, returnUrl | Anonymous | Submit the form: login |
| GET | `/Account/Register` | - | Anonymous | Show the form: register |
| POST | `/Account/Register` | model | Anonymous | Submit the form: register |
| POST | `/Account/Logout` | - | Anonymous | Logout |
| GET | `/Account/AccessDenied` | - | Anonymous | Access denied |

### 2.2 Home (public pages)

Access: Anonymous

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/` | - | Anonymous | Main page or list |
| GET | `/Home/Teacher/{id}` | id | Anonymous | Teacher |
| GET | `/Home/Privacy` | - | Anonymous | Privacy |
| GET | `/Home/Error` | - | Anonymous | Error |

### 2.3 Profile

Access: Any signed-in user

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/Profile/ChangePassword` | - | Any signed-in user | Show the form: change password |
| POST | `/Profile/ChangePassword` | model | Any signed-in user | Submit the form: change password |

### 2.4 Notifications

Access: Any signed-in user

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/Notifications` | - | Any signed-in user | Main page or list |
| POST | `/Notifications/Open/{id}` | id | Any signed-in user | Open |
| POST | `/Notifications/MarkAllRead` | - | Any signed-in user | Mark all read |

### 2.5 Admin

Access: Admin

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/Admin` | - | Admin | Main page or list |
| GET | `/Admin/Teachers` | - | Admin | Teachers |
| GET | `/Admin/CreateTeacher` | - | Admin | Show the form: create teacher |
| POST | `/Admin/CreateTeacher` | model | Admin | Submit the form: create teacher |
| POST | `/Admin/ToggleTeacherStatus/{id}` | id | Admin | Toggle teacher status |
| GET | `/Admin/Courses` | - | Admin | Courses |
| POST | `/Admin/ToggleCourseVisibility/{id}` | id | Admin | Toggle course visibility |
| POST | `/Admin/DeleteCourse/{id}` | id | Admin | Delete course |
| GET | `/Admin/Reports` | - | Admin | Reports |
| GET | `/Admin/Students` | search, status, page | Admin | Students |
| GET | `/Admin/StudentDetails/{id}` | id | Admin | Student details |
| GET | `/Admin/EditStudent/{id}` | id | Admin | Show the form: edit student |
| POST | `/Admin/EditStudent` | model | Admin | Submit the form: edit student |
| POST | `/Admin/ToggleStudentStatus/{id}` | id | Admin | Toggle student status |
| POST | `/Admin/DeleteStudent/{id}` | id | Admin | Delete student |
| POST | `/Admin/RestoreStudent/{id}` | id | Admin | Restore student |
| GET | `/Admin/Parents` | - | Admin | Parents |
| GET | `/Admin/CreateParent` | studentId | Admin | Show the form: create parent |
| POST | `/Admin/CreateParent` | model | Admin | Submit the form: create parent |
| GET | `/Admin/ParentDetails/{id}` | id, studentId | Admin | Parent details |
| POST | `/Admin/LinkStudent` | parentId, studentId | Admin | Link student |
| POST | `/Admin/UnlinkStudent` | parentId, studentId | Admin | Unlink student |
| POST | `/Admin/ToggleParentStatus/{id}` | id | Admin | Toggle parent status |
| GET | `/Admin/Payments` | status | Admin | Payments |
| GET | `/Admin/Receipt/{id}` | id | Admin | Receipt |
| POST | `/Admin/ApprovePayment/{id}` | id | Admin | Approve payment |
| POST | `/Admin/RejectPayment/{id}` | id, rejectionReason | Admin | Reject payment |
| GET | `/Admin/PendingUsers` | - | Admin | Pending users |
| POST | `/Admin/ApproveUser/{id}` | id | Admin | Approve user |
| POST | `/Admin/RejectUser/{id}` | id | Admin | Reject user |

### 2.6 Teacher: courses

Access: Teacher

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/TeacherCourses` | - | Teacher | Main page or list |
| GET | `/TeacherCourses/Create` | - | Teacher | Show the form: create |
| POST | `/TeacherCourses/Create` | model | Teacher | Submit the form: create |
| GET | `/TeacherCourses/Edit/{id}` | id | Teacher | Show the form: edit |
| POST | `/TeacherCourses/Edit/{id}` | id, model | Teacher | Submit the form: edit |
| POST | `/TeacherCourses/TogglePublish/{id}` | id | Teacher | Toggle publish |
| POST | `/TeacherCourses/Delete/{id}` | id | Teacher | Delete |

### 2.7 Teacher: lessons

Access: Teacher

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/TeacherLessons` | courseId | Teacher | Main page or list |
| GET | `/TeacherLessons/Create` | courseId | Teacher | Show the form: create |
| POST | `/TeacherLessons/Create` | model | Teacher | Submit the form: create |
| GET | `/TeacherLessons/Edit/{id}` | id | Teacher | Show the form: edit |
| POST | `/TeacherLessons/Edit/{id}` | id, model | Teacher | Submit the form: edit |
| POST | `/TeacherLessons/Move/{id}` | id, courseId, up | Teacher | Move |
| POST | `/TeacherLessons/Delete/{id}` | id, courseId | Teacher | Delete |

### 2.8 Teacher: exams, questions and grading

Access: Teacher

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/Exams/Create` | - | Teacher | Show the form: create |
| POST | `/Exams/Create` | model | Teacher | Submit the form: create |
| GET | `/Exams/AddQuestion` | examId | Teacher | Show the form: add question |
| POST | `/Exams/AddQuestion` | model | Teacher | Submit the form: add question |
| GET | `/Exams/MyExams` | - | Teacher | My exams |
| GET | `/Exams/Leaderboard/{id}` | id, pageSize | Teacher | Leaderboard |
| POST | `/Exams/TogglePublish/{id}` | id | Teacher | Toggle publish |
| POST | `/Exams/Edit` | model | Teacher | Submit the form: edit |
| GET | `/Exams/Edit/{id}` | id | Teacher | Show the form: edit |
| GET | `/Exams/ManageQuestions` | examId | Teacher | Manage questions |
| GET | `/Exams/EditQuestion/{id}` | id | Teacher | Show the form: edit question |
| GET | `/Exams/PendingGrading` | - | Teacher | Pending grading |
| GET | `/Exams/GradeAttempt/{id}` | id | Teacher | Grade attempt |
| POST | `/Exams/GradeAttempt/{id}` | id, model | Teacher | Grade attempt |
| POST | `/Exams/EditQuestion` | model | Teacher | Submit the form: edit question |
| POST | `/Exams/DeleteQuestion/{id}` | id | Teacher | Delete question |
| POST | `/Exams/DeleteExam/{id}` | id | Teacher | Delete exam |

### 2.9 Student: catalog, subscription and payments

Access: Student

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/StudentCourses` | - | Student | Main page or list |
| GET | `/StudentCourses/Details/{id}` | id | Student | Details |
| GET | `/StudentCourses/Subscribe/{id}` | id | Student | Show the form: subscribe |
| POST | `/StudentCourses/Subscribe/{id}` | id, model | Student | Submit the form: subscribe |
| POST | `/StudentCourses/EnrollFree/{id}` | id | Student | Enroll free |
| GET | `/StudentCourses/MyPayments` | - | Student | My payments |

### 2.10 Student: learning

Access: Student

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/StudentLearning/MyCourses` | - | Student | My courses |
| GET | `/StudentLearning/Learn/{id}` | id, lessonId | Student | Learn |
| POST | `/StudentLearning/SetCompleted` | courseId, lessonId, completed | Student | Set completed |

### 2.11 Student: exams

Access: Student

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/StudentExams/Available` | - | Student | Available |
| GET | `/StudentExams/Details/{id}` | id | Student | Details |
| POST | `/StudentExams/Start/{id}` | id | Student | Start |
| GET | `/StudentExams/Take/{id}` | id | Student | Take |
| GET | `/StudentExams/SubmitExpired/{id}` | id | Student | Submit expired |
| GET | `/StudentExams/History` | - | Student | History |
| GET | `/StudentExams/AttemptDetails/{id}` | id | Student | Attempt details |
| POST | `/StudentExams/Submit/{id}` | id, model | Student | Submit |
| POST | `/StudentExams/SaveAnswer/{id}` | id, model | Student | Save answer |

### 2.12 Parent

Access: Parent

| Method | URL | Parameters | Access | What it does |
|--------|-----|------------|--------|--------------|
| GET | `/Parent` | - | Parent | Main page or list |
| GET | `/Parent/Child/{id}` | id | Parent | Child |

**Total: 96 endpoints.**

## 3. Typical request flow

1. The user opens `/Account/Login` (GET) and submits the form (POST).
2. On success the server sets the Identity cookie and redirects to the main page of the user's role.
3. Each next request sends the cookie. The server checks the role, runs the action, and returns a view or a redirect.
4. `POST /Account/Logout` clears the cookie.
