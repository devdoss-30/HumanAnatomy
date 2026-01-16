using System.Collections;
using System.Threading.Tasks;
using Firebase.Firestore;
using Firebase.Extensions;
using UnityEngine;
using TMPro;

public class ProgressTracker : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text progressText;

    private FirebaseFirestore db;
    private ListenerRegistration progressListener;

    private async void Start()
    {
        db = FirebaseFirestore.DefaultInstance;
        await InitializeProgressTracking();
    }

    private async Task InitializeProgressTracking()
    {
        // Wait until SessionManager has valid data
        int waitTime = 0;
        while ((string.IsNullOrEmpty(SessionManager.StudentId) || string.IsNullOrEmpty(SessionManager.Grade)) && waitTime < 5000)
        {
            Debug.Log("Waiting for SessionManager data...");
            await Task.Delay(500);
            waitTime += 500;
        }

        // Check again after waiting
        if (string.IsNullOrEmpty(SessionManager.StudentId) || string.IsNullOrEmpty(SessionManager.Grade))
        {
            Debug.LogWarning("?? Missing studentId or gradeLevel after waiting — cannot start progress listener.");
            return;
        }

        string studentId = SessionManager.StudentId;
        string gradeLevel = SessionManager.Grade;

        Debug.Log($"? Starting progress listener for {studentId}, Grade: {gradeLevel}");

        ListenToProgress(studentId, gradeLevel);
    }

    private void ListenToProgress(string studentId, string gradeLevel)
    {
        // Example Firestore path: Grades/{gradeLevel}/Students/{studentId}/Progress
        CollectionReference progressRef = db
            .Collection("Grades")
            .Document(gradeLevel)
            .Collection("Students")
            .Document(studentId)
            .Collection("Progress");

        progressListener = progressRef.Listen(snapshot =>
        {
            if (snapshot != null && snapshot.Count > 0)
            {
                int completed = 0;
                foreach (var doc in snapshot.Documents)
                {
                    bool isDone = doc.GetValue<bool>("completed");
                    if (isDone) completed++;
                }

                progressText.text = $"Progress: {completed}/{snapshot.Count}";
            }
            else
            {
                progressText.text = "Progress: 0/0";
            }
        });
    }

    private void OnDestroy()
    {
        // Clean up Firestore listener
        if (progressListener != null)
        {
            progressListener.Stop();
            progressListener = null;
        }
    }
}
