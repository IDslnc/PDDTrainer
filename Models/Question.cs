using System;
using System.Collections.Generic;

namespace PDDTrainer.Models
{
    public class Question
    {
        public int TicketNumber { get; set; }           // номер билета (1-20)
        public int NumberInTicket { get; set; }        // номер вопроса внутри билета (1-40)
        public string Text { get; set; } = string.Empty;
        public string? ImageRelativePath { get; set; } // "Test_file\6\R_0.jpg" или "Вопрос без изображения"
        public int CorrectAnswer { get; set; }         // номер правильного ответа (1,2,3...)
        public string Explanation { get; set; } = string.Empty;
        public List<string> Answers { get; set; } = new List<string>(); // варианты ответа

        // Вспомогательные свойства
        public string ImageFullPath =>
            string.IsNullOrWhiteSpace(ImageRelativePath)
                ? string.Empty
                : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ImageRelativePath);

        public bool HasImage =>
        !string.IsNullOrWhiteSpace(ImageRelativePath)
            && !ImageRelativePath.Contains("без изображения", StringComparison.OrdinalIgnoreCase);
    }

    public class Ticket
    {
        public int Number { get; set; }
        public List<Question> Questions { get; set; } = new List<Question>();
    }
}