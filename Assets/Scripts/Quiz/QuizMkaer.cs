using Firebase.Extensions;
using Firebase.Firestore;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class QuizMenuManager : MonoBehaviour
{
    [Header("UI References")]
    public RectTransform quizListContainer;
    public GameObject quizButtonPrefab;
    public TMP_Text noQuizText; // Assign in Inspector

    private FirebaseFirestore db;

    void Start()
    {
        Debug.Log("Initializing Quiz Menu...");
        db = FirebaseFirestore.DefaultInstance;

        string sectionId = SessionManager.SectionID;
        string studentId = SessionManager.StudentId;

        if (string.IsNullOrEmpty(sectionId) || string.IsNullOrEmpty(studentId))
        {
            Debug.LogError("SessionManager info missing. Cannot load quizzes.");
            ShowNoQuizText(true);
            return;
        }

        LoadQuizzes(sectionId, studentId);
    }

    async void LoadQuizzes(string sectionId, string studentId)
    {
        ShowNoQuizText(false);

        try
        {
            var quizSnapshot = await db.Collection("quizzes")
                .WhereArrayContains("section_ids", sectionId)
                .GetSnapshotAsync();

            var attemptsSnapshot = await db.Collection("quiz_attempts")
                .WhereEqualTo("studentId", studentId)
                .GetSnapshotAsync();

            Dictionary<string, int> attemptsDict = new Dictionary<string, int>();
            foreach (var doc in attemptsSnapshot.Documents)
            {
                string quizIdKey = doc.ContainsField("quizId") ? doc.GetValue<string>("quizId") : "";
                int attemptsLeft = doc.ContainsField("attemptsLeft") ? doc.GetValue<int>("attemptsLeft") : 0;
                if (!string.IsNullOrEmpty(quizIdKey))
                    attemptsDict[quizIdKey] = attemptsLeft;
            }

            foreach (Transform child in quizListContainer)
                Destroy(child.gameObject);

            int visibleQuizCount = 0;

            foreach (var doc in quizSnapshot.Documents)
            {
                string quizId = doc.Id;
                string title = doc.ContainsField("title") ? doc.GetValue<string>("title") : "Untitled Quiz";
                int defaultAttempts = doc.ContainsField("attemptsAllowed") ? doc.GetValue<int>("attemptsAllowed") : 1;

                // Handle deadline
                DateTime? deadline = null;
                if (doc.ContainsField("closeAt"))
                {
                    try
                    {
                        Timestamp ts = doc.GetValue<Timestamp>("closeAt");
                        if (ts != null) deadline = ts.ToDateTime();
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"Failed to parse deadline for quiz '{title}': {e.Message}");
                    }
                }

                bool isExpired = deadline.HasValue && DateTime.UtcNow > deadline.Value.ToUniversalTime();
                if (isExpired)
                {
                    Debug.Log($"Skipping expired quiz: {title}");
                    continue;
                }

                int attemptsLeft = attemptsDict.ContainsKey(quizId) ? attemptsDict[quizId] : defaultAttempts;
                if (attemptsLeft <= 0)
                {
                    Debug.Log($"Skipping quiz '{title}' — no attempts left");
                    continue;
                }

                string quizType = doc.ContainsField("quizType") ? doc.GetValue<string>("quizType") : "mcq";

                // Instantiate button
                GameObject buttonObj = Instantiate(quizButtonPrefab, quizListContainer);
                QuizItem item = buttonObj.GetComponent<QuizItem>();
                if (item == null)
                {
                    Debug.LogError("quizButtonPrefab missing QuizItem component!");
                    continue;
                }

                item.Setup(quizId, title, attemptsLeft, deadline, (id, name) =>
                    OnQuizSelected(id, name, quizType), quizType);

                visibleQuizCount++;
            }

            ShowNoQuizText(visibleQuizCount == 0);
            Debug.Log($"Loaded {visibleQuizCount} quizzes for section {sectionId}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to load quizzes: {ex.Message}");
            ShowNoQuizText(true);
        }
    }

    private void ShowNoQuizText(bool show)
    {
        if (noQuizText != null)
            noQuizText.gameObject.SetActive(show);
    }

    void OnQuizSelected(string quizId, string quizTitle, string quizType)
    {
        string studentId = SessionManager.StudentId;
        if (string.IsNullOrEmpty(studentId)) return;

        string docId = $"{studentId}_{quizId}";
        DocumentReference attemptRef = db.Collection("quiz_attempts").Document(docId);

        attemptRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (!task.IsCompletedSuccessfully)
            {
                Debug.LogError("Failed to fetch attempt document");
                return;
            }

            DocumentSnapshot doc = task.Result;
            int newAttempts = 1;

            if (!doc.Exists)
            {
                int firstAttempts = 1; // default first attempt
                var data = new Dictionary<string, object>
                {
                    {"studentId", studentId},
                    {"quizId", quizId},
                    {"attemptsLeft", firstAttempts - 1},
                    {"lastAttempt", Timestamp.GetCurrentTimestamp()}
                };
                attemptRef.SetAsync(data).ContinueWithOnMainThread(_ =>
                {
                    Debug.Log($"First attempt created for quiz '{quizTitle}'");
                    StartQuiz(quizId, quizTitle, quizType);
                });
            }
            else
            {
                int attemptsLeft = doc.ContainsField("attemptsLeft") ? doc.GetValue<int>("attemptsLeft") : 0;
                if (attemptsLeft <= 0)
                {
                    Debug.LogWarning("No attempts left for this quiz");
                    return;
                }

                int newAttemptsLeft = Mathf.Max(0, attemptsLeft - 1);
                attemptRef.UpdateAsync(new Dictionary<string, object>
                {
                    {"attemptsLeft", newAttemptsLeft},
                    {"lastAttempt", Timestamp.GetCurrentTimestamp()}
                }).ContinueWithOnMainThread(_ =>
                {
                    Debug.Log($"Attempt decremented, {newAttemptsLeft} left for '{quizTitle}'");
                    StartQuiz(quizId, quizTitle, quizType);
                });
            }
        });
    }

    void StartQuiz(string quizId, string quizTitle, string quizType)
    {
        PlayerPrefs.SetString("selected_quiz_id", quizId);
        PlayerPrefs.SetString("selected_quiz_title", quizTitle);
        PlayerPrefs.SetString("selected_quiz_type", quizType);
        PlayerPrefs.Save();
        SceneManager.LoadScene("QuizScenee");
    }

  
}
