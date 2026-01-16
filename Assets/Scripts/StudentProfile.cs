using Firebase.Firestore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StudentProfile : MonoBehaviour
{
    [Header("Profile UI References")]
    public TMP_Text nameText;
    public TMP_Text gradeLevelText;
    public TMP_Text sectionText;
    public TMP_Text studentIdText;

    [Header("Keyboard Handling")]
    public RectTransform mainPanel;
    private Vector2 originalPos;
    private bool keyboardVisible;

    [Header("Quiz History UI")]
    public Transform quizListParent;
    public GameObject quizItemPrefab;
    public TMP_Dropdown sortingDropdown;

    [Header("Search UI")]
    public TMP_InputField quizSearchInput;
    public TMP_Text noResultsText;

    [Header("Progress UI")]
    public Slider progressBar;
    public TMP_Text progressLabel;

    private FirebaseFirestore db;
    private List<QuizHistoryData> quizHistory = new();
    private List<GameObject> loadedQuizItems = new();
    private ListenerRegistration progressListener;

    private float searchDelay = 0.25f;
    private float lastTypeTime;
    private bool isTyping;

    private string studentId;
    private string grade_level;

    private async void Start()
    {
        db = FirebaseFirestore.DefaultInstance;
        studentId = SessionManager.StudentId;

        if (string.IsNullOrEmpty(studentId))
        {
            Debug.LogError("? No studentId found in SessionManager.");
            return;
        }

        await LoadStudentProfile(studentId);
        await LoadQuizHistory(studentId);

        if (!string.IsNullOrEmpty(grade_level))
            StartProgressListener(studentId);
        else
            Debug.LogWarning("? Cannot start progress listener — missing grade level.");

        if (quizSearchInput != null)
            quizSearchInput.onValueChanged.AddListener(delegate { OnSearchChanged(); });

        if (sortingDropdown != null)
            sortingDropdown.onValueChanged.AddListener(delegate { SortAndDisplayQuizHistory(); });
    }

    private void Update()
    {
        HandleKeyboard();

        if (isTyping && Time.time - lastTypeTime > searchDelay)
        {
            isTyping = false;
            FilterQuizList(quizSearchInput.text.Trim().ToLower());
        }
    }
    public void GoToChangePassword()
    {
        SceneManager.LoadScene("ChangePassword");
    }
    // ---------------------------
    // Load Student Profile
    // ---------------------------
    private async Task LoadStudentProfile(string studentId)
    {
        try
        {
            DocumentReference studentRef = db.Collection("students").Document(studentId);
            DocumentSnapshot studentSnap = await studentRef.GetSnapshotAsync();

            if (!studentSnap.Exists)
            {
                Debug.LogWarning($"? No student data found for ID {studentId}");
                return;
            }

            string firstName = GetFieldValue<string>(studentSnap, "first_name", "N/A");
            string lastName = GetFieldValue<string>(studentSnap, "last_name", "N/A");
            grade_level = studentSnap.ContainsField("grade_level")
                ? studentSnap.GetValue<object>("grade_level").ToString()
                : "N/A";
            string sectionId = GetFieldValue<string>(studentSnap, "section_id", "N/A");
            string studentCode = GetFieldValue<string>(studentSnap, "student_code", "N/A");

            string sectionName = await GetSectionName(sectionId);

            nameText.text = $"{firstName} {lastName}";
            gradeLevelText.text = $"Grade {grade_level}";
            sectionText.text = $"Section: {sectionName}";
            studentIdText.text = $"Student ID: {studentCode}";

            Debug.Log($"? Loaded profile for {firstName} {lastName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"? Error loading student profile: {e.Message}");
        }
    }

    private async Task<string> GetSectionName(string sectionId)
    {
        if (string.IsNullOrEmpty(sectionId))
            return "N/A";

        try
        {
            DocumentSnapshot sectionSnap = await db.Collection("sections").Document(sectionId).GetSnapshotAsync();
            if (sectionSnap.Exists && sectionSnap.ContainsField("name"))
                return sectionSnap.GetValue<string>("name");
        }
        catch (Exception e)
        {
            Debug.LogError($"? Error fetching section name: {e.Message}");
        }

        return "Unknown Section";
    }

    private T GetFieldValue<T>(DocumentSnapshot snapshot, string field, T defaultValue)
    {
        try
        {
            if (snapshot.ContainsField(field))
            {
                object value = snapshot.GetValue<object>(field);
                if (value is T) return (T)value;
                return (T)Convert.ChangeType(value, typeof(T));
            }
        }
        catch { }
        return defaultValue;
    }

    // ---------------------------
    // ?? Integrated Progress Listener
    // ---------------------------
    private void StartProgressListener(string studentId)
    {
        if (progressBar == null || progressLabel == null)
        {
            Debug.LogWarning("? Progress UI not assigned.");
            return;
        }

        CollectionReference moduleProgressRef = db.Collection("module_progress")
            .Document(studentId)
            .Collection("modules");

        progressListener = moduleProgressRef.Listen(snapshot =>
        {
            // ? Skip if this object or its UI has been destroyed
            if (this == null || progressBar == null || progressLabel == null)
            {
                Debug.LogWarning("? Progress listener skipped — object destroyed.");
                return;
            }

            if (snapshot == null || snapshot.Count == 0)
            {
                progressBar.value = 0;
                progressLabel.text = "0%";
                return;
            }

            int totalModules = snapshot.Count;
            int completedCount = 0;

            foreach (var doc in snapshot.Documents)
            {
                if (doc.ContainsField("completed") && doc.GetValue<bool>("completed"))
                    completedCount++;
            }

            float progress = (float)completedCount / totalModules;
            progressBar.value = progress;
            progressLabel.text = $"{Mathf.RoundToInt(progress * 100)}%";
        });

        Debug.Log($"? Progress listener started for student {studentId}");
    }
    private void OnDestroy()
    {
        if (progressListener != null)
        {
            progressListener.Stop();
            progressListener = null;
            Debug.Log("?? Progress listener stopped.");
        }
    }

    // ---------------------------
    // Load Quiz History (UTC+8)
    // ---------------------------
    private async Task LoadQuizHistory(string studentId)
    {
        try
        {
            // ? Fetch from quiz_responses instead of quiz_submissions
            QuerySnapshot responsesSnapshot = await db.Collection("quiz_responses")
                .WhereEqualTo("studentId", studentId)
                .GetSnapshotAsync();

            quizHistory.Clear();

            // ? Ensure PH timezone
            TimeZoneInfo phTimeZone;
            try
            {
                phTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time");
            }
            catch
            {
                phTimeZone = TimeZoneInfo.CreateCustomTimeZone("PH Time", TimeSpan.FromHours(8), "PH Time", "PH Time");
            }

            Dictionary<string, QuizHistoryData> latestResponses = new Dictionary<string, QuizHistoryData>();

            foreach (DocumentSnapshot response in responsesSnapshot.Documents)
            {
                var data = response.ToDictionary();

                // ? Match Firestore field names in quiz_responses
                string quizTitle = data.ContainsKey("quizTitle") ? data["quizTitle"].ToString() : "Untitled Quiz";
                double score = data.ContainsKey("score") ? Convert.ToDouble(data["score"]) : 0;

                DateTime timestamp = DateTime.MinValue;
                if (data.ContainsKey("timestamp") && data["timestamp"] is Timestamp ts)
                {
                    timestamp = TimeZoneInfo.ConvertTimeFromUtc(ts.ToDateTime().ToUniversalTime(), phTimeZone);
                }

                // ? Keep only the latest attempt per quiz
                if (latestResponses.ContainsKey(quizTitle))
                {
                    if (timestamp > latestResponses[quizTitle].Timestamp)
                    {
                        latestResponses[quizTitle] = new QuizHistoryData
                        {
                            QuizTitle = quizTitle,
                            Score = score,
                            Timestamp = timestamp
                        };
                    }
                }
                else
                {
                    latestResponses[quizTitle] = new QuizHistoryData
                    {
                        QuizTitle = quizTitle,
                        Score = score,
                        Timestamp = timestamp
                    };
                }
            }

            quizHistory = latestResponses.Values.ToList();
            SortAndDisplayQuizHistory();

            Debug.Log($"? Total latest quizzes loaded: {quizHistory.Count}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"? Error loading quiz history: {ex.Message}");
        }
    }


    // ---------------------------
    // Sorting + Display
    // ---------------------------
    private void SortAndDisplayQuizHistory()
    {
        foreach (Transform child in quizListParent)
            Destroy(child.gameObject);

        List<QuizHistoryData> sortedList = quizHistory;

        if (sortingDropdown != null)
        {
            switch (sortingDropdown.value)
            {
                case 0: sortedList = quizHistory.OrderByDescending(q => q.Timestamp).ToList(); break;
                case 1: sortedList = quizHistory.OrderBy(q => q.Timestamp).ToList(); break;
                case 2: sortedList = quizHistory.OrderByDescending(q => q.Score).ToList(); break;
                case 3: sortedList = quizHistory.OrderBy(q => q.Score).ToList(); break;
            }
        }

        loadedQuizItems.Clear();

        foreach (var quiz in sortedList)
        {
            GameObject item = Instantiate(quizItemPrefab, quizListParent);
            item.SetActive(true);

            TMP_Text titleText = item.transform.Find("QuizTitle")?.GetComponent<TMP_Text>();
            TMP_Text scoreText = item.transform.Find("QuizScore")?.GetComponent<TMP_Text>();
            TMP_Text dateText = item.transform.Find("QuizDate")?.GetComponent<TMP_Text>();

            if (titleText) titleText.text = quiz.QuizTitle;
            if (scoreText) scoreText.text = $"Score: {quiz.Score}";
            if (dateText) dateText.text = quiz.Timestamp == DateTime.MinValue ? "-" : quiz.Timestamp.ToString("MMM dd, yyyy - h:mm tt");

            loadedQuizItems.Add(item);
        }

        if (noResultsText != null)
            noResultsText.gameObject.SetActive(sortedList.Count == 0);
    }

    // ---------------------------
    // Keyboard + Search
    // ---------------------------
    void HandleKeyboard()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (TouchScreenKeyboard.visible)
        {
            if (!keyboardVisible)
            {
                keyboardVisible = true;
                if (mainPanel != null)
                    mainPanel.anchoredPosition = new Vector2(originalPos.x, 300f);
            }
        }
        else if (keyboardVisible)
        {
            keyboardVisible = false;
            if (mainPanel != null)
                mainPanel.anchoredPosition = originalPos;
        }
#endif
    }

    private void OnSearchChanged()
    {
        lastTypeTime = Time.time;
        isTyping = true;
    }

    private void FilterQuizList(string searchTerm)
    {
        int visibleCount = 0;

        foreach (var item in loadedQuizItems)
        {
            TMP_Text titleText = item.transform.Find("QuizTitle")?.GetComponent<TMP_Text>();
            TMP_Text dateText = item.transform.Find("QuizDate")?.GetComponent<TMP_Text>();
            TMP_Text scoreText = item.transform.Find("QuizScore")?.GetComponent<TMP_Text>();

            if (titleText == null || dateText == null || scoreText == null)
                continue;

            string title = titleText.text.ToLower();
            string date = dateText.text.ToLower();
            string score = scoreText.text.ToLower();

            bool match = string.IsNullOrEmpty(searchTerm)
                         || title.Contains(searchTerm)
                         || date.Contains(searchTerm)
                         || score.Contains(searchTerm);

            item.SetActive(match);
            if (match) visibleCount++;
        }

        if (noResultsText != null)
            noResultsText.gameObject.SetActive(visibleCount == 0);
    }

    // ---------------------------
    // Local Record Class
    // ---------------------------
    [System.Serializable]
    public class QuizHistoryData
    {
        public string QuizTitle;
        public double Score;
        public DateTime Timestamp;
    }
}
