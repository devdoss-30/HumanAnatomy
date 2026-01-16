using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class QuizItem : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text titleText;
    public TMP_Text attemptsText;
    public TMP_Text deadlineText;
    public TMP_Text quizTypeText; // NEW — for showing quiz type
    public Button takeQuizButton;

    /// <summary>
    /// Setup the quiz item UI and button callback
    /// </summary>
    /// <param name="id">Quiz ID</param>
    /// <param name="title">Quiz Title</param>
    /// <param name="attempts">Remaining Attempts</param>
    /// <param name="closeAtTime">Deadline</param>
    /// <param name="onClickAction">Button click callback</param>
    /// <param name="quizType">Type of the quiz</param>
    public void Setup(string id, string title, int attempts, DateTime? closeAtTime, Action<string, string> onClickAction, string quizType)
    {
        // Auto-assign TMP references if missing
        if (titleText == null) titleText = transform.Find("TitleText")?.GetComponent<TMP_Text>();
        if (attemptsText == null) attemptsText = transform.Find("AttemptsText")?.GetComponent<TMP_Text>();
        if (deadlineText == null) deadlineText = transform.Find("DeadlineText")?.GetComponent<TMP_Text>();
        if (quizTypeText == null) quizTypeText = transform.Find("QuizTypeText")?.GetComponent<TMP_Text>();
        if (takeQuizButton == null) takeQuizButton = transform.Find("TakeQuizButton")?.GetComponent<Button>();

        // Check for missing references
        if (titleText == null || attemptsText == null || deadlineText == null || quizTypeText == null)
        {
            Debug.LogError("? Missing TMP_Text reference in QuizItem prefab!");
            return;
        }

        // Update UI
        titleText.text = title;
        attemptsText.text = $"Attempts: {attempts}";
        deadlineText.text = closeAtTime.HasValue
            ? $"Deadline: {closeAtTime.Value:MMM dd, yyyy hh:mm tt}"
            : "Deadline: None";
        quizTypeText.text = quizType; // Show the quiz type

        // Setup button click
        takeQuizButton.onClick.RemoveAllListeners();
        takeQuizButton.onClick.AddListener(() => onClickAction?.Invoke(id, title));
    }

    // Optional enum for internal use
    public enum QuizType
    {
        MultipleChoice,
        TrueOrFalse,
        FillInTheBlank,
        MultipleSelection,
        MatchingType
    }
}
