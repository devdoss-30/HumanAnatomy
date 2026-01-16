using UnityEngine;

public static class SessionManager
{
    public static string StudentId { get; set; }
    public static string FirstName { get; set; }
    public static string LastName { get; set; }
    public static string SectionID { get; set; }
    public static string Email { get; set; }
    public static string Grade { get; set; }
    public static string Gender { get; set; }
    public static string Age { get; set; }

    public static void ClearSession()
    {
        StudentId = null;
        FirstName = null;
        LastName = null;
        SectionID = null;
        Email = null;
        Grade = null;
        Gender = null;
        Age = null;

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}
