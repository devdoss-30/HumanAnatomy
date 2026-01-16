using Firebase.Firestore;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FirestoreLogin : MonoBehaviour
{
    private static FirestoreLogin instance;

    [Header("Firestore")]
    private FirebaseFirestore db;

    [Header("UI Panels")]
    public GameObject loadingPanel;
    public GameObject logoPanel;
    public GameObject loginPanel;
    public GameObject termsPanel;

    [Header("Timing")]
    public float loadingDelay = 2f;
    public float logoDelay = 1f;

    [Header("Login UI")]
    public TMP_InputField studentCodeInput;
    public TMP_InputField passwordInput;
    public TMP_Text warningLoginText;
    public TMP_Text confirmLoginText;

    [Header("Password Toggle UI")]
    public Image eyeIcon;
    public Sprite eyeOpenSprite;
    public Sprite eyeSlashSprite;
    private bool isHidden = true;

    // Internal
    private string currentStudentID;
    private bool isFirstLoginWithTerms = false;

    // 🔹 Prevent duplicate instances
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        db = FirebaseFirestore.DefaultInstance;

        loadingPanel.SetActive(true);
        logoPanel.SetActive(false);
        loginPanel.SetActive(false);
        if (termsPanel != null) termsPanel.SetActive(false);

        // 🔹 Reconnect login button listener to prevent "lost function"
        Button loginBtn = loginPanel.GetComponentInChildren<Button>();
        if (loginBtn != null)
        {
            loginBtn.onClick.RemoveAllListeners();
            loginBtn.onClick.AddListener(LoginButton);
        }

        StartCoroutine(PanelSequence());
    }

    IEnumerator PanelSequence()
    {
        yield return new WaitForSeconds(loadingDelay);
        loadingPanel.SetActive(false);
        logoPanel.SetActive(true);
    }

    public void ContinueToLogin()
    {
        logoPanel.SetActive(false);
        loginPanel.SetActive(true);
    }

    public void TogglePassword()
    {
        if (passwordInput == null) return;

        if (isHidden)
        {
            passwordInput.contentType = TMP_InputField.ContentType.Standard;
            passwordInput.inputType = TMP_InputField.InputType.Standard;
            if (eyeIcon != null && eyeSlashSprite != null)
                eyeIcon.sprite = eyeSlashSprite;
        }
        else
        {
            passwordInput.contentType = TMP_InputField.ContentType.Password;
            passwordInput.inputType = TMP_InputField.InputType.Password;
            passwordInput.asteriskChar = '•';
            if (eyeIcon != null && eyeOpenSprite != null)
                eyeIcon.sprite = eyeOpenSprite;
        }

        isHidden = !isHidden;
        passwordInput.ForceLabelUpdate();
    }

    public void LoginButton()
    {
        string code = studentCodeInput.text.Trim();
        string password = passwordInput.text.Trim();

        warningLoginText.text = "";
        confirmLoginText.text = "";

        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(password))
        {
            warningLoginText.text = "Please enter both fields.";
            return;
        }

        StartCoroutine(LoginWithStudentCode(code, password));
    }

    private IEnumerator LoginWithStudentCode(string studentCode, string enteredPassword)
    {
        warningLoginText.text = "";
        confirmLoginText.text = "";

        var query = db.Collection("students").WhereEqualTo("student_code", studentCode).Limit(1);
        var queryTask = query.GetSnapshotAsync();
        yield return new WaitUntil(() => queryTask.IsCompleted);

        if (queryTask.Exception != null)
        {
            warningLoginText.text = "Connection error.";
            Debug.LogError("Firestore error: " + queryTask.Exception);
            yield break;
        }

        var snapshot = queryTask.Result;
        if (snapshot.Count == 0)
        {
            warningLoginText.text = "Student code not found.";
            yield break;
        }

        var doc = snapshot.Documents.First();
        var data = doc.ToDictionary();

        if (!data.ContainsKey("auth"))
        {
            warningLoginText.text = "Account missing auth data.";
            yield break;
        }

        var authData = data["auth"] as Dictionary<string, object>;
        string storedHash = authData.ContainsKey("hash_b64") ? authData["hash_b64"].ToString() : null;
        string storedSalt = authData.ContainsKey("salt_b64") ? authData["salt_b64"].ToString() : null;

        if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(storedSalt))
        {
            warningLoginText.text = "Invalid account data.";
            yield break;
        }

        string computedHash = ComputePBKDF2(enteredPassword, storedSalt, 100000);

        if (computedHash == storedHash)
        {
            Debug.Log("✅ Login success for: " + studentCode);
            currentStudentID = doc.Id;

            // Safely convert fields
            string firstName = SafeToString(data, "first_name");
            string lastName = SafeToString(data, "last_name");
            string sectionID = SafeToString(data, "section_id");
            string email = SafeToString(data, "email");
            string grade = SafeToString(data, "grade");
            string gender = SafeToString(data, "gender");
            string age = SafeToString(data, "age");

            // Save session
            SessionManager.StudentId = studentCode;
            SessionManager.FirstName = firstName;
            SessionManager.LastName = lastName;
            SessionManager.SectionID = sectionID;
            SessionManager.Email = email;
            SessionManager.Grade = grade;
            SessionManager.Gender = gender;
            SessionManager.Age = age;

            // Store locally
            PlayerPrefs.SetString("student_code", SessionManager.StudentId);
            PlayerPrefs.SetString("first_name", SessionManager.FirstName);
            PlayerPrefs.SetString("last_name", SessionManager.LastName);
            PlayerPrefs.SetString("section_id", SessionManager.SectionID);
            PlayerPrefs.SetString("email", SessionManager.Email);
            PlayerPrefs.SetString("grade", SessionManager.Grade);
            PlayerPrefs.SetString("gender", SessionManager.Gender);
            PlayerPrefs.SetString("age", SessionManager.Age);
            PlayerPrefs.Save();

            bool acceptedTerms = PlayerPrefs.GetInt("accepted_terms_" + studentCode, 0) == 1;

            if (!acceptedTerms)
            {
                Debug.Log("⚠️ Showing Terms locally...");
                isFirstLoginWithTerms = true;
                loginPanel.SetActive(false);
                termsPanel.SetActive(true);
                yield break;
            }

            confirmLoginText.text = "Login Successful!";
            yield return new WaitForSeconds(0.5f);
            SceneManager.LoadScene("MainMenuScene");
        }
        else
        {
            warningLoginText.text = "Incorrect password.";
            Debug.Log("❌ Wrong password for " + studentCode);
        }
    }

    private string SafeToString(Dictionary<string, object> data, string key)
    {
        if (!data.ContainsKey(key) || data[key] == null)
            return "";

        object val = data[key];
        return val is string ? (string)val : val.ToString();
    }

    public void OnAcceptTerms()
    {
        if (!isFirstLoginWithTerms || string.IsNullOrEmpty(currentStudentID)) return;

        Debug.Log("✅ Terms accepted locally.");

        PlayerPrefs.SetInt("accepted_terms_" + SessionManager.StudentId, 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene("MainMenuScene");
    }

    public void GoToChangePassword()
    {
        SceneManager.LoadScene("ChangePassword");
    }

    public void OnDeclineTerms()
    {
        Debug.Log("❌ Terms declined. Returning to login...");
        if (termsPanel != null) termsPanel.SetActive(false);
        if (loginPanel != null) loginPanel.SetActive(true);
        if (warningLoginText != null)
            warningLoginText.text = "You must accept the terms to continue.";
    }

    private string ComputePBKDF2(string password, string saltBase64, int iterations = 100000, int outBytes = 32)
    {
        byte[] salt = System.Convert.FromBase64String(saltBase64);
        using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
        {
            byte[] hash = pbkdf2.GetBytes(outBytes);
            return System.Convert.ToBase64String(hash);
        }
    }
}
