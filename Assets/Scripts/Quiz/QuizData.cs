using System;
using System.Collections.Generic;

[Serializable]
public class QuizData
{
    public string title;
    public string quizType;
    public string section_id;
    public List<string> section_ids;
    public List<QuizQuestion> questions;
}
