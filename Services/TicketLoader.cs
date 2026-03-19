using PDDTrainer.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PDDTrainer.Services
{
    public class TicketLoader
    {
        private readonly string _rootFolder;

        public TicketLoader(string rootFolder = "Test_file")
        {
            _rootFolder = rootFolder;
        }

        /// <summary>
        /// Загружает ВСЕ билеты (1–20)
        /// </summary>
        public List<Ticket> LoadAllTickets()
        {
            var tickets = new List<Ticket>();

            for (int ticketNum = 1; ticketNum <= 20; ticketNum++)
            {
                string folder = Path.Combine(_rootFolder, ticketNum.ToString());
                string biletPath = Path.Combine(folder, "bilet.txt");

                if (!Directory.Exists(folder) || !File.Exists(biletPath))
                    continue;

                var ticket = new Ticket { Number = ticketNum };
                var questions = ParseBiletFile(biletPath, ticketNum);

                ticket.Questions.AddRange(questions);
                tickets.Add(ticket);
            }

            return tickets;
        }

        /// <summary>
        /// Загружает только один билет (для быстрого теста)
        /// </summary>
        public Ticket? LoadSingleTicket(int ticketNumber)
        {
            string folder = Path.Combine(_rootFolder, ticketNumber.ToString());
            string biletPath = Path.Combine(folder, "bilet.txt");

            if (!File.Exists(biletPath)) return null;

            var ticket = new Ticket { Number = ticketNumber };
            ticket.Questions.AddRange(ParseBiletFile(biletPath, ticketNumber));
            return ticket;
        }

        private List<Question> ParseBiletFile(string filePath, int ticketNumber)
        {
            var questions = new List<Question>();
            var lines = File.ReadAllLines(filePath);
            int i = 0;

            while (i < lines.Length)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrWhiteSpace(line))
                {
                    i++;
                    continue;
                }

                // Начало нового вопроса: строка вида "1. Вопрос?" или "1.Сколько..." (с или без пробела после точки)
                Match match = Regex.Match(line, @"^(\d+)\.\s*(.*)");
                if (match.Success)
                {
                    var question = new Question
                    {
                        TicketNumber = ticketNumber,
                        NumberInTicket = int.Parse(match.Groups[1].Value),  // Номер из первой строки
                        Text = match.Groups[2].Value.Trim()
                    };

                    i++;  // Переходим к следующей строке

                    // Строка 2: путь к картинке (всегда)
                    if (i < lines.Length)
                    {
                        question.ImageRelativePath = lines[i].Trim();
                        i++;
                    }

                    // Строка 3: "Правильный ответ:X" (опционально, но в твоём примере всегда)
                    if (i < lines.Length)
                    {
                        string correctLine = lines[i].Trim();
                        if (correctLine.StartsWith("Правильный ответ:", StringComparison.OrdinalIgnoreCase))
                        {
                            string numStr = correctLine.Replace("Правильный ответ:", "").Trim();
                            if (int.TryParse(numStr, out int corr))
                                question.CorrectAnswer = corr;
                            i++;
                        }
                    }

                    // Строка 4+: объяснение (собираем все строки до строки с тремя цифрами)
                    string explanation = "";
                    while (i < lines.Length)
                    {
                        string explLine = lines[i].Trim();
                        if (Regex.IsMatch(explLine, @"^\d+\s+\d+\s+\d+$"))
                            break;  // Нашли строку "1 3 2" — стоп
                        if (!string.IsNullOrWhiteSpace(explLine))
                            explanation += explLine + " ";
                        i++;
                    }
                    question.Explanation = explanation.Trim();

                    // Строка с "N M K" (N — номер в билете, M — кол-во вариантов, K — правильный)
                    if (i < lines.Length)
                    {
                        string numsLine = lines[i].Trim();
                        var nums = numsLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (nums.Length == 3 &&
                            int.TryParse(nums[0], out int numInTicket) &&
                            int.TryParse(nums[1], out int numOptions) &&
                            int.TryParse(nums[2], out int correct))
                        {
                            question.NumberInTicket = numInTicket;  // Перезаписываем из этой строки (более надёжно)
                            question.CorrectAnswer = correct;       // Перезаписываем правильный ответ
                            i++;

                            // Теперь собираем ровно numOptions строк с вариантами
                            question.Answers = new List<string>();
                            for (int opt = 0; opt < numOptions; opt++)
                            {
                                if (i < lines.Length)
                                {
                                    string optLine = lines[i].Trim();
                                    // Удаляем префикс "1. ", "2. " и т.д.
                                    optLine = Regex.Replace(optLine, @"^\d+\.\s*", "");
                                    question.Answers.Add(optLine);
                                    i++;
                                }
                                else
                                {
                                    // Если меньше вариантов — предупреждение в debug
                                    System.Diagnostics.Debug.WriteLine($"Warning: Not enough options for question {question.NumberInTicket} in ticket {ticketNumber}");
                                    break;
                                }
                            }
                        }
                        else
                        {
                            // Если нет строки с цифрами — пропускаем вопрос
                            System.Diagnostics.Debug.WriteLine($"Warning: Invalid nums line '{numsLine}' for question in ticket {ticketNumber}");
                            i++;
                            continue;
                        }
                    }

                    questions.Add(question);
                }
                else
                {
                    i++;  // Пропускаем неожиданную строку
                }
            }

            return questions;
        }
    }
}