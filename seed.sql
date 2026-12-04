START TRANSACTION;

INSERT INTO Modules (Name, Code, Description, Credits)
SELECT sample.Name, sample.Code, sample.Description, sample.Credits
FROM (
    SELECT 'Programming Fundamentals' AS Name, 'CS101' AS Code, 'Introduction to programming and problem solving.' AS Description, 6 AS Credits
    UNION ALL SELECT 'Database Systems', 'DB201', 'Relational data modeling and SQL.', 5
    UNION ALL SELECT 'Web Application Development', 'WEB301', 'Building and testing web applications.', 5
    UNION ALL SELECT 'Object-Oriented Programming', 'CS102', 'Classes, interfaces, and reusable software design.', 6
    UNION ALL SELECT 'Data Engineering Basics', 'DB202', 'Data processing, relational design, and database operations.', 5
    UNION ALL SELECT 'API Design and Testing', 'WEB302', 'REST API design, documentation, and automated testing.', 5
    UNION ALL SELECT 'Algorithms and Data Structures', 'CS201', 'Complexity analysis, sorting, trees, and graphs.', 6
    UNION ALL SELECT 'Operating Systems', 'CS301', 'Processes, memory management, and file systems.', 5
    UNION ALL SELECT 'Computer Networks', 'NET201', 'Network layers, routing, and protocols.', 5
    UNION ALL SELECT 'Information Security', 'SEC301', 'Cryptography, authentication, and secure design.', 5
    UNION ALL SELECT 'Introduction to Machine Learning', 'AI201', 'Supervised learning and model evaluation.', 6
    UNION ALL SELECT 'Discrete Mathematics', 'MAT101', 'Logic, sets, combinatorics, and graph theory.', 4
) AS sample
WHERE NOT EXISTS (SELECT 1 FROM Modules m WHERE m.Code = sample.Code);

INSERT INTO Students (FirstName, LastName, Email)
SELECT sample.FirstName, sample.LastName, sample.Email
FROM (
    SELECT 'Jonas' AS FirstName, 'Kazlauskas' AS LastName, 'jonas@example.test' AS Email
    UNION ALL SELECT 'Ieva', 'Petrauskiene', 'ieva@example.test'
    UNION ALL SELECT 'Mantas', 'Jankauskas', 'mantas@example.test'
    UNION ALL SELECT 'Greta', 'Vaitkute', 'greta@example.test'
    UNION ALL SELECT 'Tomas', 'Balciunas', 'tomas@example.test'
    UNION ALL SELECT 'Emilija', 'Kazlauskiene', 'emilija@example.test'
    UNION ALL SELECT 'Paulius', 'Savickas', 'paulius@example.test'
    UNION ALL SELECT 'Monika', 'Stankeviciute', 'monika@example.test'
    UNION ALL SELECT 'Darius', 'Varnas', 'darius@example.test'
    UNION ALL SELECT 'Egle', 'Rimkute', 'egle@example.test'
    UNION ALL SELECT 'Lukas', 'Ambrazas', 'student01@example.test'
    UNION ALL SELECT 'Austeja', 'Butkute', 'student02@example.test'
    UNION ALL SELECT 'Rokas', 'Cesnauskas', 'student03@example.test'
    UNION ALL SELECT 'Kamile', 'Daukantaite', 'student04@example.test'
    UNION ALL SELECT 'Matas', 'Eidukas', 'student05@example.test'
    UNION ALL SELECT 'Gabija', 'Format', 'student06@example.test'
    UNION ALL SELECT 'Dovydas', 'Gudaitis', 'student07@example.test'
    UNION ALL SELECT 'Ugne', 'Hofmanaite', 'student08@example.test'
    UNION ALL SELECT 'Arnas', 'Ivanauskas', 'student09@example.test'
    UNION ALL SELECT 'Viktorija', 'Jonaityte', 'student10@example.test'
    UNION ALL SELECT 'Justas', 'Kavaliauskas', 'student11@example.test'
    UNION ALL SELECT 'Ruta', 'Lukosiute', 'student12@example.test'
    UNION ALL SELECT 'Edvinas', 'Mockus', 'student13@example.test'
    UNION ALL SELECT 'Aiste', 'Norkute', 'student14@example.test'
    UNION ALL SELECT 'Simas', 'Ozolas', 'student15@example.test'
    UNION ALL SELECT 'Liepa', 'Pocyte', 'student16@example.test'
    UNION ALL SELECT 'Nojus', 'Radzevicius', 'student17@example.test'
    UNION ALL SELECT 'Indre', 'Sabaliauskaite', 'student18@example.test'
    UNION ALL SELECT 'Benas', 'Tamosaitis', 'student19@example.test'
    UNION ALL SELECT 'Samanta', 'Urbonaite', 'student20@example.test'
) AS sample
WHERE NOT EXISTS (SELECT 1 FROM Students s WHERE s.Email = sample.Email);

INSERT INTO Enrollments (ModuleId, StudentId)
SELECT m.Id, s.Id
FROM (
    SELECT 'CS101' AS Code, 'jonas@example.test' AS Email
    UNION ALL SELECT 'CS101', 'ieva@example.test'
    UNION ALL SELECT 'CS101', 'mantas@example.test'
    UNION ALL SELECT 'DB201', 'ieva@example.test'
    UNION ALL SELECT 'DB201', 'mantas@example.test'
    UNION ALL SELECT 'DB201', 'greta@example.test'
    UNION ALL SELECT 'WEB301', 'jonas@example.test'
    UNION ALL SELECT 'WEB301', 'greta@example.test'
    UNION ALL SELECT 'WEB301', 'tomas@example.test'
    UNION ALL SELECT 'CS102', 'emilija@example.test'
    UNION ALL SELECT 'CS102', 'paulius@example.test'
    UNION ALL SELECT 'CS102', 'darius@example.test'
    UNION ALL SELECT 'DB202', 'emilija@example.test'
    UNION ALL SELECT 'DB202', 'monika@example.test'
    UNION ALL SELECT 'DB202', 'darius@example.test'
    UNION ALL SELECT 'WEB302', 'paulius@example.test'
    UNION ALL SELECT 'WEB302', 'monika@example.test'
    UNION ALL SELECT 'WEB302', 'egle@example.test'
    UNION ALL SELECT 'CS201', 'student01@example.test'
    UNION ALL SELECT 'CS201', 'student02@example.test'
    UNION ALL SELECT 'CS201', 'student03@example.test'
    UNION ALL SELECT 'CS201', 'student04@example.test'
    UNION ALL SELECT 'CS201', 'student05@example.test'
    UNION ALL SELECT 'CS201', 'student06@example.test'
    UNION ALL SELECT 'CS301', 'student03@example.test'
    UNION ALL SELECT 'CS301', 'student04@example.test'
    UNION ALL SELECT 'CS301', 'student07@example.test'
    UNION ALL SELECT 'CS301', 'student08@example.test'
    UNION ALL SELECT 'CS301', 'student09@example.test'
    UNION ALL SELECT 'NET201', 'student05@example.test'
    UNION ALL SELECT 'NET201', 'student06@example.test'
    UNION ALL SELECT 'NET201', 'student10@example.test'
    UNION ALL SELECT 'NET201', 'student11@example.test'
    UNION ALL SELECT 'NET201', 'student12@example.test'
    UNION ALL SELECT 'SEC301', 'student09@example.test'
    UNION ALL SELECT 'SEC301', 'student10@example.test'
    UNION ALL SELECT 'SEC301', 'student13@example.test'
    UNION ALL SELECT 'SEC301', 'student14@example.test'
    UNION ALL SELECT 'SEC301', 'student15@example.test'
    UNION ALL SELECT 'AI201', 'student01@example.test'
    UNION ALL SELECT 'AI201', 'student02@example.test'
    UNION ALL SELECT 'AI201', 'student16@example.test'
    UNION ALL SELECT 'AI201', 'student17@example.test'
    UNION ALL SELECT 'AI201', 'student18@example.test'
    UNION ALL SELECT 'AI201', 'student19@example.test'
    UNION ALL SELECT 'MAT101', 'student07@example.test'
    UNION ALL SELECT 'MAT101', 'student08@example.test'
    UNION ALL SELECT 'MAT101', 'student19@example.test'
    UNION ALL SELECT 'MAT101', 'student20@example.test'
    UNION ALL SELECT 'MAT101', 'student01@example.test'
    UNION ALL SELECT 'CS101', 'student01@example.test'
    UNION ALL SELECT 'CS101', 'student02@example.test'
    UNION ALL SELECT 'CS101', 'student03@example.test'
    UNION ALL SELECT 'CS101', 'student04@example.test'
    UNION ALL SELECT 'CS101', 'student05@example.test'
    UNION ALL SELECT 'CS101', 'student06@example.test'
    UNION ALL SELECT 'CS101', 'student07@example.test'
    UNION ALL SELECT 'CS101', 'student08@example.test'
    UNION ALL SELECT 'CS101', 'student09@example.test'
    UNION ALL SELECT 'CS101', 'student10@example.test'
    UNION ALL SELECT 'CS101', 'student11@example.test'
    UNION ALL SELECT 'CS101', 'student12@example.test'
    UNION ALL SELECT 'CS101', 'student13@example.test'
    UNION ALL SELECT 'CS101', 'student14@example.test'
    UNION ALL SELECT 'CS101', 'student15@example.test'
    UNION ALL SELECT 'CS101', 'student16@example.test'
    UNION ALL SELECT 'CS101', 'student17@example.test'
    UNION ALL SELECT 'CS101', 'student18@example.test'
    UNION ALL SELECT 'CS101', 'student19@example.test'
    UNION ALL SELECT 'CS101', 'student20@example.test'
) AS sample
JOIN Modules m ON m.Code = sample.Code
JOIN Students s ON s.Email = sample.Email
WHERE NOT EXISTS (
    SELECT 1 FROM Enrollments e WHERE e.ModuleId = m.Id AND e.StudentId = s.Id
);

INSERT INTO Grades (Value, Date, Comment, EnrollmentId)
SELECT sample.Value, sample.Date, sample.Comment, e.Id
FROM (
    SELECT 'CS101' AS Code, 'jonas@example.test' AS Email, 9 AS Value, '2026-11-10 09:00:00' AS Date, 'Programming quiz' AS Comment
    UNION ALL SELECT 'CS101', 'jonas@example.test', 10, '2026-11-24 09:00:00', 'Programming assignment'
    UNION ALL SELECT 'CS101', 'ieva@example.test', 8, '2026-11-15 10:00:00', 'Programming quiz'
    UNION ALL SELECT 'CS101', 'mantas@example.test', 6, '2026-11-20 10:00:00', 'Programming assignment'
    UNION ALL SELECT 'DB201', 'ieva@example.test', 9, '2026-11-12 11:00:00', 'SQL test'
    UNION ALL SELECT 'DB201', 'mantas@example.test', 8, '2026-11-18 11:00:00', 'Data modeling exercise'
    UNION ALL SELECT 'DB201', 'mantas@example.test', 9, '2026-11-25 11:00:00', 'SQL test'
    UNION ALL SELECT 'DB201', 'greta@example.test', 10, '2026-11-21 12:00:00', 'Database project'
    UNION ALL SELECT 'WEB301', 'jonas@example.test', 9, '2026-11-13 13:00:00', 'Web fundamentals quiz'
    UNION ALL SELECT 'WEB301', 'greta@example.test', 8, '2026-11-19 13:00:00', 'Frontend assignment'
    UNION ALL SELECT 'WEB301', 'tomas@example.test', 7, '2026-11-26 13:00:00', 'Web fundamentals quiz'
    UNION ALL SELECT 'CS102', 'emilija@example.test', 8, '2026-11-11 09:00:00', 'Object-oriented concepts quiz'
    UNION ALL SELECT 'CS102', 'paulius@example.test', 9, '2026-11-18 09:00:00', 'Class design assignment'
    UNION ALL SELECT 'CS102', 'paulius@example.test', 10, '2026-11-25 09:00:00', 'Object-oriented concepts quiz'
    UNION ALL SELECT 'CS102', 'darius@example.test', 7, '2026-11-21 09:00:00', 'Class design assignment'
    UNION ALL SELECT 'DB202', 'emilija@example.test', 9, '2026-11-12 10:00:00', 'Data transformation exercise'
    UNION ALL SELECT 'DB202', 'monika@example.test', 8, '2026-11-19 10:00:00', 'Database operations test'
    UNION ALL SELECT 'DB202', 'darius@example.test', 9, '2026-11-22 10:00:00', 'Data engineering project'
    UNION ALL SELECT 'WEB302', 'paulius@example.test', 9, '2026-11-13 11:00:00', 'REST endpoint design'
    UNION ALL SELECT 'WEB302', 'monika@example.test', 8, '2026-11-20 11:00:00', 'API integration test'
    UNION ALL SELECT 'WEB302', 'egle@example.test', 7, '2026-11-15 11:00:00', 'REST endpoint design'
    UNION ALL SELECT 'WEB302', 'egle@example.test', 9, '2026-11-27 11:00:00', 'API integration test'
    UNION ALL SELECT 'CS201', 'student01@example.test', 7, '2026-11-03 10:00:00', 'Assignment'
    UNION ALL SELECT 'CS201', 'student01@example.test', 9, '2026-12-13 11:00:00', 'Midterm test'
    UNION ALL SELECT 'CS201', 'student02@example.test', 10, '2026-11-07 10:00:00', 'Lab work'
    UNION ALL SELECT 'CS201', 'student02@example.test', 6, '2026-12-17 11:00:00', 'Assignment'
    UNION ALL SELECT 'CS201', 'student03@example.test', 7, '2026-11-11 10:00:00', 'Project'
    UNION ALL SELECT 'CS201', 'student03@example.test', 9, '2026-12-21 11:00:00', 'Lab work'
    UNION ALL SELECT 'CS201', 'student04@example.test', 10, '2026-11-15 10:00:00', 'Quiz'
    UNION ALL SELECT 'CS201', 'student04@example.test', 6, '2026-12-25 11:00:00', 'Project'
    UNION ALL SELECT 'CS201', 'student05@example.test', 7, '2026-11-19 10:00:00', 'Midterm test'
    UNION ALL SELECT 'CS201', 'student05@example.test', 9, '2026-12-01 11:00:00', 'Quiz'
    UNION ALL SELECT 'CS201', 'student06@example.test', 10, '2026-11-23 10:00:00', 'Assignment'
    UNION ALL SELECT 'CS201', 'student06@example.test', 6, '2026-12-05 11:00:00', 'Midterm test'
    UNION ALL SELECT 'CS301', 'student03@example.test', 7, '2026-11-19 10:00:00', 'Quiz'
    UNION ALL SELECT 'CS301', 'student03@example.test', 9, '2026-12-01 11:00:00', 'Project'
    UNION ALL SELECT 'CS301', 'student04@example.test', 10, '2026-11-23 10:00:00', 'Midterm test'
    UNION ALL SELECT 'CS301', 'student04@example.test', 6, '2026-12-05 11:00:00', 'Quiz'
    UNION ALL SELECT 'CS301', 'student07@example.test', 7, '2026-11-03 10:00:00', 'Midterm test'
    UNION ALL SELECT 'CS301', 'student07@example.test', 9, '2026-12-13 11:00:00', 'Quiz'
    UNION ALL SELECT 'CS301', 'student08@example.test', 10, '2026-11-07 10:00:00', 'Assignment'
    UNION ALL SELECT 'CS301', 'student08@example.test', 6, '2026-12-17 11:00:00', 'Midterm test'
    UNION ALL SELECT 'CS301', 'student09@example.test', 7, '2026-11-11 10:00:00', 'Lab work'
    UNION ALL SELECT 'CS301', 'student09@example.test', 9, '2026-12-21 11:00:00', 'Assignment'
    UNION ALL SELECT 'NET201', 'student05@example.test', 8, '2026-11-05 10:00:00', 'Project'
    UNION ALL SELECT 'NET201', 'student05@example.test', 10, '2026-12-15 11:00:00', 'Lab work'
    UNION ALL SELECT 'NET201', 'student06@example.test', 5, '2026-11-09 10:00:00', 'Quiz'
    UNION ALL SELECT 'NET201', 'student06@example.test', 7, '2026-12-19 11:00:00', 'Project'
    UNION ALL SELECT 'NET201', 'student10@example.test', 5, '2026-11-19 10:00:00', 'Assignment'
    UNION ALL SELECT 'NET201', 'student10@example.test', 7, '2026-12-01 11:00:00', 'Midterm test'
    UNION ALL SELECT 'NET201', 'student11@example.test', 8, '2026-11-23 10:00:00', 'Lab work'
    UNION ALL SELECT 'NET201', 'student11@example.test', 10, '2026-12-05 11:00:00', 'Assignment'
    UNION ALL SELECT 'NET201', 'student12@example.test', 5, '2026-11-27 10:00:00', 'Project'
    UNION ALL SELECT 'NET201', 'student12@example.test', 7, '2026-12-09 11:00:00', 'Lab work'
    UNION ALL SELECT 'SEC301', 'student09@example.test', 8, '2026-11-23 10:00:00', 'Assignment'
    UNION ALL SELECT 'SEC301', 'student09@example.test', 10, '2026-12-05 11:00:00', 'Midterm test'
    UNION ALL SELECT 'SEC301', 'student10@example.test', 5, '2026-11-27 10:00:00', 'Lab work'
    UNION ALL SELECT 'SEC301', 'student10@example.test', 7, '2026-12-09 11:00:00', 'Assignment'
    UNION ALL SELECT 'SEC301', 'student13@example.test', 8, '2026-11-07 10:00:00', 'Lab work'
    UNION ALL SELECT 'SEC301', 'student13@example.test', 10, '2026-12-17 11:00:00', 'Assignment'
    UNION ALL SELECT 'SEC301', 'student14@example.test', 5, '2026-11-11 10:00:00', 'Project'
    UNION ALL SELECT 'SEC301', 'student14@example.test', 7, '2026-12-21 11:00:00', 'Lab work'
    UNION ALL SELECT 'SEC301', 'student15@example.test', 8, '2026-11-15 10:00:00', 'Quiz'
    UNION ALL SELECT 'SEC301', 'student15@example.test', 10, '2026-12-25 11:00:00', 'Project'
    UNION ALL SELECT 'AI201', 'student01@example.test', 7, '2026-11-17 10:00:00', 'Midterm test'
    UNION ALL SELECT 'AI201', 'student01@example.test', 9, '2026-12-27 11:00:00', 'Quiz'
    UNION ALL SELECT 'AI201', 'student02@example.test', 10, '2026-11-21 10:00:00', 'Assignment'
    UNION ALL SELECT 'AI201', 'student02@example.test', 6, '2026-12-03 11:00:00', 'Midterm test'
    UNION ALL SELECT 'AI201', 'student16@example.test', 10, '2026-11-23 10:00:00', 'Project'
    UNION ALL SELECT 'AI201', 'student16@example.test', 6, '2026-12-05 11:00:00', 'Lab work'
    UNION ALL SELECT 'AI201', 'student17@example.test', 7, '2026-11-27 10:00:00', 'Quiz'
    UNION ALL SELECT 'AI201', 'student17@example.test', 9, '2026-12-09 11:00:00', 'Project'
    UNION ALL SELECT 'AI201', 'student18@example.test', 10, '2026-11-03 10:00:00', 'Midterm test'
    UNION ALL SELECT 'AI201', 'student18@example.test', 6, '2026-12-13 11:00:00', 'Quiz'
    UNION ALL SELECT 'AI201', 'student19@example.test', 7, '2026-11-07 10:00:00', 'Assignment'
    UNION ALL SELECT 'AI201', 'student19@example.test', 9, '2026-12-17 11:00:00', 'Midterm test'
    UNION ALL SELECT 'MAT101', 'student07@example.test', 8, '2026-11-13 10:00:00', 'Assignment'
    UNION ALL SELECT 'MAT101', 'student07@example.test', 10, '2026-12-23 11:00:00', 'Midterm test'
    UNION ALL SELECT 'MAT101', 'student08@example.test', 5, '2026-11-17 10:00:00', 'Lab work'
    UNION ALL SELECT 'MAT101', 'student08@example.test', 7, '2026-12-27 11:00:00', 'Assignment'
    UNION ALL SELECT 'MAT101', 'student19@example.test', 8, '2026-11-13 10:00:00', 'Project'
    UNION ALL SELECT 'MAT101', 'student19@example.test', 10, '2026-12-23 11:00:00', 'Lab work'
    UNION ALL SELECT 'MAT101', 'student20@example.test', 5, '2026-11-17 10:00:00', 'Quiz'
    UNION ALL SELECT 'MAT101', 'student20@example.test', 7, '2026-12-27 11:00:00', 'Project'
    UNION ALL SELECT 'MAT101', 'student01@example.test', 8, '2026-11-09 10:00:00', 'Midterm test'
    UNION ALL SELECT 'MAT101', 'student01@example.test', 10, '2026-12-19 11:00:00', 'Quiz'
    UNION ALL SELECT 'CS101', 'student01@example.test', 6, '2026-11-02 08:00:00', 'Assignment'
    UNION ALL SELECT 'CS101', 'student02@example.test', 7, '2026-11-03 08:00:00', 'Project'
    UNION ALL SELECT 'CS101', 'student03@example.test', 8, '2026-11-04 08:00:00', 'Midterm test'
    UNION ALL SELECT 'CS101', 'student04@example.test', 9, '2026-11-05 08:00:00', 'Lab work'
    UNION ALL SELECT 'CS101', 'student05@example.test', 10, '2026-11-06 08:00:00', 'Quiz'
    UNION ALL SELECT 'CS101', 'student06@example.test', 5, '2026-11-07 08:00:00', 'Assignment'
    UNION ALL SELECT 'CS101', 'student07@example.test', 6, '2026-11-08 08:00:00', 'Project'
    UNION ALL SELECT 'CS101', 'student08@example.test', 7, '2026-11-09 08:00:00', 'Midterm test'
    UNION ALL SELECT 'CS101', 'student09@example.test', 8, '2026-11-10 08:00:00', 'Lab work'
    UNION ALL SELECT 'CS101', 'student10@example.test', 9, '2026-11-11 08:00:00', 'Quiz'
    UNION ALL SELECT 'CS101', 'student11@example.test', 10, '2026-11-12 08:00:00', 'Assignment'
    UNION ALL SELECT 'CS101', 'student12@example.test', 5, '2026-11-13 08:00:00', 'Project'
    UNION ALL SELECT 'CS101', 'student13@example.test', 6, '2026-11-14 08:00:00', 'Midterm test'
    UNION ALL SELECT 'CS101', 'student14@example.test', 7, '2026-11-15 08:00:00', 'Lab work'
    UNION ALL SELECT 'CS101', 'student15@example.test', 8, '2026-11-16 08:00:00', 'Quiz'
    UNION ALL SELECT 'CS101', 'student16@example.test', 9, '2026-11-17 08:00:00', 'Assignment'
    UNION ALL SELECT 'CS101', 'student17@example.test', 10, '2026-11-18 08:00:00', 'Project'
    UNION ALL SELECT 'CS101', 'student18@example.test', 5, '2026-11-19 08:00:00', 'Midterm test'
    UNION ALL SELECT 'CS101', 'student19@example.test', 6, '2026-11-20 08:00:00', 'Lab work'
    UNION ALL SELECT 'CS101', 'student20@example.test', 7, '2026-11-21 08:00:00', 'Quiz'
) AS sample
JOIN Modules m ON m.Code = sample.Code
JOIN Students s ON s.Email = sample.Email
JOIN Enrollments e ON e.ModuleId = m.Id AND e.StudentId = s.Id
WHERE NOT EXISTS (
    SELECT 1 FROM Grades g
    WHERE g.EnrollmentId = e.Id AND g.Value = sample.Value
      AND g.Date = sample.Date AND g.Comment = sample.Comment
);

COMMIT;
