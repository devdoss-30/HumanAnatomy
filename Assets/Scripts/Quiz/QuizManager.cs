using Firebase.Extensions;
using Firebase.Firestore;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class QuizManager : MonoBehaviour
{
    [Header("Firestore")]
    public string quizId;

    [Header("UI References")]
    public TMP_Text questionText;
    public TMP_Text progressText;
    public Button nextButton;
    public Button prevButton;
    public Button btnViewCorrectAnswers;

    [Header("References")]
    public GameObject correctedPrefab;
    public Transform reviewParent;

    [Header("Panels")]
    public GameObject mcqPanel;
    public GameObject tfPanel;
    public GameObject multiPanel;
    public GameObject identPanel;

    [Header("MCQ Choices")]
    public Button[] mcqButtons;

    [Header("True/False Choices")]
    public Button trueButton;
    public Button falseButton;

    [Header("Multi-select Choices")]
    public Toggle[] multiToggles;

    [Header("Identification Input")]
    public TMP_InputField identInput;

    [Header("Review Panel")]
    public GameObject reviewPanel;
    public Transform reviewContentParent;
    public GameObject reviewItemPrefab;
    public Button submitButton;
    public Button reviewBackButton;

    [Header("Score Panel")]
    public GameObject scorePanel;
    public TMP_Text scoreText;
    public TMP_Text attemptsLeftText;
    public Button retryButton;
    [Header("Corrected Answers View")]
    public GameObject correctedPanel;
    public Transform correctedContentParent;
    public GameObject correctedItemPrefab;
    public Button correctedBackButton;

    // ?? Internal Data
    private FirebaseFirestore db;
    private List<QuizQuestion> questions = new List<QuizQuestion>();
    private Dictionary<int, object> userAnswers = new Dictionary<int, object>();
    private int currentIndex = 0;
    private int totalPoints = 0;
    private int score = 0;
    private string attemptDocId;
    private int attemptsLeft = 3;
    private bool hasDecremented = false;

    async void Start()
    {
        db = FirebaseFirestore.DefaultInstance;
        quizId = PlayerPrefs.GetString("selected_quiz_id", quizId);
        attemptDocId = $"{SessionManager.StudentId}_{quizId}";

        nextButton.onClick.AddListener(NextQuestion);
        prevButton.onClick.AddListener(PrevQuestion);
        reviewBackButton.onClick.AddListener(ReturnToQuizFromReview);
        submitButton.onClick.AddListener(SubmitQuiz);
        retryButton.onClick.AddListener(RetryQuizButton);
        btnViewCorrectAnswers.onClick.AddListener(ShowCorrectedAnswersPanel);

        await LoadAttempts();
        await LoadQuizFromFirestore();
    }

    // ? Load attempts from Firestore and decrement by 1 only once
    async System.Threading.Tasks.Task LoadAttempts()
    {
        DocumentReference attemptRef = db.Collection("quiz_attempts").Document(attemptDocId);
        DocumentSnapshot snapshot = await attemptRef.GetSnapshotAsync();

        if (!snapshot.Exists)
        {
            Debug.LogError($"? Attempt record not found for {attemptDocId}. Creating default.");
            attemptsLeft = 3;

            await attemptRef.SetAsync(new Dictionary<string, object>
            {
                { "studentId", SessionManager.StudentId },
                { "quizId", quizId },
                { "attemptsLeft", attemptsLeft },
                { "lastAttempt", null }
            });
        }
        else
        {
            attemptsLeft = snapshot.ContainsField("attemptsLeft")
                ? snapshot.GetValue<int>("attemptsLeft")
                : 3;
        }

        // ? Decrement attempt only once per session
        if (!hasDecremented)
        {
            if (attemptsLeft > 0)
            {
                attemptsLeft--;
                await attemptRef.UpdateAsync(new Dictionary<string, object>
                {
                    { "attemptsLeft", attemptsLeft },
                    { "lastAttempt", Timestamp.GetCurrentTimestamp() }
                });
                hasDecremented = true;
            }
        }

        // ? Update UI
        if (attemptsLeft <= 0)
        {
            attemptsLeftText.text = "No attempts left!";
            retryButton.interactable = false;
        }
        else
        {
            attemptsLeftText.text = $"Attempts left: {attemptsLeft}";
        }

        Debug.Log($"?? Attempts for {quizId}: {attemptsLeft}");
    }
    public void ShowCorrectedAnswersPanel()
    {
        // Hide other panels
        reviewPanel.SetActive(false);
        scorePanel.SetActive(false);
        correctedPanel.SetActive(true);

        // Clear old items
        foreach (Transform child in correctedContentParent)
            Destroy(child.gameObject);

        // Populate corrected answers
        for (int i = 0; i < questions.Count; i++)
        {
            QuizQuestion q = questions[i];
            GameObject item = Instantiate(correctedItemPrefab, correctedContentParent);

            TMP_Text questionTxt = item.transform.Find("QuestionText")?.GetComponent<TMP_Text>();
            TMP_Text yourTxt = item.transform.Find("YourAnswerText")?.GetComponent<TMP_Text>();
            TMP_Text correctTxt = item.transform.Find("CorrectAnswerText")?.GetComponent<TMP_Text>();

            if (questionTxt != null)
                questionTxt.text = $"{i + 1}. {q.text}";

            string userAnswer = "No answer";
            if (userAnswers.ContainsKey(i))
            {
                switch (q.type.ToLower())
                {
                    case "mcq":
                    case "tf":
                        int idx = (int)userAnswers[i];
                        if (q.choices != null && idx < q.choices.Count)
                            userAnswer = q.choices[idx];
                        else
                            userAnswer = (idx == 0) ? "True" : "False";
                        break;

                    case "multi":
                        List<int> sel = userAnswers[i] as List<int>;
                        if (sel != null && sel.Count > 0)
                            userAnswer = string.Join(", ", sel.ConvertAll(x => q.choices[x]));
                        break;

                    case "ident":
                        userAnswer = userAnswers[i].ToString();
                        break;
                }
            }

            string correctAnswer = "";
            if (q.type == "multi" && q.correctIndices.Count > 0)
                correctAnswer = string.Join(", ", q.correctIndices.ConvertAll(x => q.choices[x]));
            else if ((q.type == "mcq" || q.type == "tf") && q.choices.Count > 0)
            {
                if (q.correctIndices.Count > 0)
                    correctAnswer = q.choices[q.correctIndices[0]];
                else if (q.correctIndex >= 0 && q.correctIndex < q.choices.Count)
                    correctAnswer = q.choices[q.correctIndex];
                else
                    correctAnswer = q.correctBool ? "True" : "False";
            }
            else if (q.type == "ident")
                correctAnswer = q.answerText;

            if (yourTxt != null) yourTxt.text = $"Your Answer: {userAnswer}";
            if (correctTxt != null) correctTxt.text = $"Correct Answer: {correctAnswer}";

            // color feedback
            if (yourTxt != null)
            {
                bool isCorrect = false;
                switch (q.type.ToLower())
                {
                    case "mcq":
                    case "tf":
                        int idx = userAnswers.ContainsKey(i) ? (int)userAnswers[i] : -1;
                        isCorrect = q.correctIndices.Contains(idx) || idx == q.correctIndex;
                        break;
                    case "multi":
                        List<int> sel = userAnswers.ContainsKey(i) ? userAnswers[i] as List<int> : new List<int>();
                        isCorrect = sel.Count == q.correctIndices.Count && !sel.Except(q.correctIndices).Any();
                        break;
                    case "ident":
                        string ans = userAnswers.ContainsKey(i) ? userAnswers[i].ToString().Trim().ToLower() : "";
                        isCorrect = ans == q.answerText.Trim().ToLower();
                        break;
                }
                yourTxt.color = isCorrect ? Color.green : Color.red;
            }
        }

        correctedBackButton.onClick.RemoveAllListeners();
        correctedBackButton.onClick.AddListener(() =>
        {
            correctedPanel.SetActive(false);
            scorePanel.SetActive(true);
        });
    }

    // ? Load quiz questions
    async System.Threading.Tasks.Task LoadQuizFromFirestore()
    {
        DocumentReference quizRef = db.Collection("quizzes").Document(quizId);
        DocumentSnapshot snapshot = await quizRef.GetSnapshotAsync();

        if (!snapshot.Exists)
        {
            Debug.LogError("?? Quiz not found in Firestore!");
            return;
        }

        if (snapshot.ContainsField("questions"))
        {
            var qList = snapshot.GetValue<List<object>>("questions");

            foreach (var q in qList)
            {
                var qData = q as Dictionary<string, object>;
                QuizQuestion question = new QuizQuestion
                {
                    text = qData.ContainsKey("text") ? qData["text"].ToString() : "",
                    type = qData.ContainsKey("type") ? qData["type"].ToString().ToLower() :
                           (qData.ContainsKey("quizType") ? qData["quizType"].ToString().ToLower() : "mcq"),
                    points = qData.ContainsKey("points") ? Convert.ToInt32(qData["points"]) : 1,
                    choices = qData.ContainsKey("choices") ? ConvertToStringList(qData["choices"]) : new List<string>(),
                    correctIndices = qData.ContainsKey("correctIndices") ? ConvertToIntList(qData["correctIndices"]) : new List<int>(),
                    correctIndex = qData.ContainsKey("correctIndex") ? Convert.ToInt32(qData["correctIndex"]) : -1,
                    correctBool = qData.ContainsKey("correctBool") && Convert.ToBoolean(qData["correctBool"]),
                    answerText = qData.ContainsKey("answerText") ? qData["answerText"].ToString() : ""
                };
                questions.Add(question);
                totalPoints += question.points;
            }

            DisplayQuestion(0);
        }
    }

    List<string> ConvertToStringList(object obj)
    {
        return ((List<object>)obj).Select(x => x.ToString()).ToList();
    }

    List<int> ConvertToIntList(object obj)
    {
        return ((List<object>)obj).Select(x => Convert.ToInt32(x)).ToList();
    }

    // ? Question display
    void DisplayQuestion(int index)
    {
        if (questions.Count == 0) return;
        if (index < 0 || index >= questions.Count) return;

        currentIndex = index;
        QuizQuestion q = questions[index];

        questionText.text = q.text;
        progressText.text = $"Question {index + 1}/{questions.Count}";

        mcqPanel.SetActive(false);
        tfPanel.SetActive(false);
        multiPanel.SetActive(false);
        identPanel.SetActive(false);

        switch (q.type)
        {
            case "mcq": mcqPanel.SetActive(true); SetupMCQ(q); break;
            case "tf": tfPanel.SetActive(true); SetupTrueFalse(q); break;
            case "multi": multiPanel.SetActive(true); SetupMultiSelect(q); break;
            case "ident": identPanel.SetActive(true); SetupIdentification(q); break;
        }

        prevButton.interactable = index > 0;
        nextButton.interactable = true;
    }

    // ?? Setup functions
    void SetupMCQ(QuizQuestion q)
    {
        for (int i = 0; i < mcqButtons.Length; i++)
        {
            int idx = i;
            if (i < q.choices.Count)
            {
                mcqButtons[i].gameObject.SetActive(true);
                mcqButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = q.choices[i];
                mcqButtons[i].onClick.RemoveAllListeners();
                mcqButtons[i].onClick.AddListener(() => SelectSingleChoice(idx));
            }
            else mcqButtons[i].gameObject.SetActive(false);
        }
    }

    void SetupTrueFalse(QuizQuestion q)
    {
        trueButton.onClick.RemoveAllListeners();
        falseButton.onClick.RemoveAllListeners();
        trueButton.onClick.AddListener(() => SelectSingleChoice(0));
        falseButton.onClick.AddListener(() => SelectSingleChoice(1));
    }
    void ReturnToQuizFromReview()
    {
        reviewPanel.SetActive(false);
        DisplayQuestion(currentIndex);
    }

    void SetupMultiSelect(QuizQuestion q)
    {
        if (!userAnswers.ContainsKey(currentIndex))
            userAnswers[currentIndex] = new List<int>();

        List<int> selected = userAnswers[currentIndex] as List<int>;

        for (int i = 0; i < multiToggles.Length; i++)
        {
            int idx = i;
            if (i < q.choices.Count)
            {
                multiToggles[i].gameObject.SetActive(true);
                multiToggles[i].GetComponentInChildren<TextMeshProUGUI>().text = q.choices[i];
                multiToggles[i].isOn = selected.Contains(i);
                multiToggles[i].onValueChanged.RemoveAllListeners();
                multiToggles[i].onValueChanged.AddListener(isOn =>
                {
                    if (isOn && !selected.Contains(idx)) selected.Add(idx);
                    else if (!isOn && selected.Contains(idx)) selected.Remove(idx);
                });
            }
            else multiToggles[i].gameObject.SetActive(false);
        }
    }

    void SetupIdentification(QuizQuestion q)
    {
        identInput.text = userAnswers.ContainsKey(currentIndex)
            ? userAnswers[currentIndex]?.ToString()
            : "";
        identInput.onEndEdit.RemoveAllListeners();
        identInput.onEndEdit.AddListener(v => userAnswers[currentIndex] = v.Trim());
    }

    void SelectSingleChoice(int index)
    {
        userAnswers[currentIndex] = index;
        NextQuestion();
    }

    void NextQuestion()
    {
        if (currentIndex < questions.Count - 1)
            DisplayQuestion(currentIndex + 1);
        else
            ShowReviewPanel();
    }

    void PrevQuestion()
    {
        if (currentIndex > 0)
            DisplayQuestion(currentIndex - 1);
    }

    // ? Review & Submit
    void ShowReviewPanel()
    {
        mcqPanel.SetActive(false);
        tfPanel.SetActive(false);
        multiPanel.SetActive(false);
        identPanel.SetActive(false);
        reviewPanel.SetActive(true);

        foreach (Transform child in reviewContentParent)
            Destroy(child.gameObject);

        for (int i = 0; i < questions.Count; i++)
        {
            QuizQuestion q = questions[i];
            string answerStr = "No answer";
            if (userAnswers.ContainsKey(i))
            {
                switch (q.type)
                {
                    case "mcq":
                        int idxMcq = (int)userAnswers[i];
                        answerStr = q.choices != null && idxMcq < q.choices.Count ? q.choices[idxMcq] : "—";
                        break;

                    case "tf":
                        int idxTf = (int)userAnswers[i];
                        answerStr = (idxTf == 0) ? "True" : "False";
                        break;

                    case "multi":
                        var sel = userAnswers[i] as List<int>;
                        answerStr = sel != null && sel.Count > 0 ? string.Join(", ", sel.ConvertAll(x => q.choices[x])) : "—";
                        break;

                    case "ident":
                        answerStr = userAnswers[i].ToString();
                        break;
                }
            }

            GameObject item = Instantiate(reviewItemPrefab, reviewContentParent);
            item.GetComponentInChildren<TextMeshProUGUI>().text = $"{i + 1}. {q.text}\nAnswer: {answerStr}";
        }
    }

    void SubmitQuiz()
    {
        score = 0;
        foreach (var (q, i) in questions.Select((q, i) => (q, i)))
        {
            if (!userAnswers.ContainsKey(i)) continue;
            bool correct = false;
            switch (q.type)
            {
                case "mcq":
                case "tf":
                    int idx = (int)userAnswers[i];
                    correct = q.correctIndices.Contains(idx) || idx == q.correctIndex ||
                              (q.type == "tf" && ((idx == 0 && q.correctBool) || (idx == 1 && !q.correctBool)));
                    break;
                case "multi":
                    var selected = userAnswers[i] as List<int>;
                    correct = selected.Count == q.correctIndices.Count && !selected.Except(q.correctIndices).Any();
                    break;
                case "ident":
                    string ans = userAnswers[i].ToString().Trim().ToLower();
                    correct = ans == q.answerText.Trim().ToLower();
                    break;
            }
            if (correct) score += q.points;
        }

        // ? Force-refresh attemptsLeft display
        attemptsLeftText.text = $"Attempts left: {attemptsLeft}";
        EndQuiz();
    }


    void EndQuiz()
    {
        reviewPanel.SetActive(false);
        scorePanel.SetActive(true);
        scoreText.text = $"{score} / {totalPoints}";
        SaveQuizResponsesToFirestore();

        btnViewCorrectAnswers.gameObject.SetActive(attemptsLeft <= 0);

        if (attemptsLeft <= 0)
            btnViewCorrectAnswers.gameObject.SetActive(true);
        else
            btnViewCorrectAnswers.gameObject.SetActive(false);

    }

    async void SaveQuizResponsesToFirestore()
    {
        Debug.Log("?? Saving quiz responses to Firestore..."); 
        CollectionReference responsesRef = db.Collection("quiz_responses");
        string responseDocId = $"{SessionManager.StudentId}_{quizId}";
        DocumentReference docRef = responsesRef.Document(responseDocId);

        List<Dictionary<string, object>> answerList = new List<Dictionary<string, object>>();

        for (int i = 0; i < questions.Count; i++)
        {
            QuizQuestion q = questions[i];
            string yourAnswer = "No answer";
            string correctAnswer = "";
            bool isCorrect = false;

            // ? Get your answer
            if (userAnswers.ContainsKey(i))
            {
                switch (q.type)
                {
                    case "mcq":
                        int idxMcq = (int)userAnswers[i];
                        yourAnswer = (q.choices != null && idxMcq < q.choices.Count) ? q.choices[idxMcq] : "—";
                        isCorrect = q.correctIndices.Contains(idxMcq) || idxMcq == q.correctIndex;
                        break;

                    case "tf":
                        int idxTf = (int)userAnswers[i];
                        yourAnswer = (idxTf == 0) ? "True" : "False";
                        isCorrect = (idxTf == 0 && q.correctBool) || (idxTf == 1 && !q.correctBool);
                        break;

                    case "multi":
                        var sel = userAnswers[i] as List<int>;
                        yourAnswer = sel != null && sel.Count > 0 ? string.Join(", ", sel.ConvertAll(x => q.choices[x])) : "—";
                        isCorrect = sel != null && sel.Count == q.correctIndices.Count && !sel.Except(q.correctIndices).Any();
                        break;

                    case "ident":
                        yourAnswer = userAnswers[i].ToString();
                        isCorrect = yourAnswer.Trim().ToLower() == q.answerText.Trim().ToLower();
                        break;
                }
            }

            // ? Get correct answer
            if (q.type == "multi" && q.correctIndices.Count > 0)
                correctAnswer = string.Join(", ", q.correctIndices.ConvertAll(x => q.choices[x]));
            else if ((q.type == "mcq" || q.type == "tf") && q.choices.Count > 0)
            {
                if (q.correctIndices.Count > 0)
                    correctAnswer = q.choices[q.correctIndices[0]];
                else if (q.correctIndex >= 0 && q.correctIndex < q.choices.Count)
                    correctAnswer = q.choices[q.correctIndex];
                else
                    correctAnswer = q.correctBool ? "True" : "False";
            }
            else if (q.type == "ident")
                correctAnswer = q.answerText;

            // ? Add to list
            answerList.Add(new Dictionary<string, object>
        {
            { "question", q.text },
            { "type", q.type },
            { "yourAnswer", yourAnswer },
            { "correctAnswer", correctAnswer },
            { "isCorrect", isCorrect },
            { "points", q.points }
        });
        }

        // ? Prepare final document data
        Dictionary<string, object> data = new Dictionary<string, object>
    {
        { "studentId", SessionManager.StudentId },
        { "quizId", quizId },
        { "score", score },
        { "totalPoints", totalPoints },
        { "submittedAt", Timestamp.GetCurrentTimestamp() },
        { "answers", answerList }
    };

        await docRef.SetAsync(data, SetOptions.MergeAll);
        Debug.Log($"? Saved quiz responses for {SessionManager.StudentId} on {quizId}");
    }


    public void RetryQuizButton()
    {
        if (attemptsLeft > 0)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        else
        {
            attemptsLeftText.text = "No attempts left!";
            retryButton.interactable = false;
        }
    }
}

[Serializable]
public class QuizQuestion
{
    public string text;
    public string type;
    public List<string> choices;
    public List<int> correctIndices;
    public int correctIndex;
    public bool correctBool;
    public string answerText;
    public int points;
}
