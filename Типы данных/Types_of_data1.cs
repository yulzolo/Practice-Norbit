using System;
using System.Globalization;
using System.Text;

/// <summary>
/// Консольное приложение для расчета вклада с капитализацией.
/// </summary>
class Program
{
    /// <summary>
    /// Считает сумму вклада на конец каждого года и собирает отчет.
    /// </summary>
    /// <param name="initialDeposit">Начальная сумма вклада в рублях.</param>
    /// <param name="years">Срок вклада в годах.</param>
    /// <param name="interestRate">Годовая ставка в процентах.</param>
    /// <returns>Многострочный отчет с суммами по годам.</returns>
    static string CalculateInterest(
        double initialDeposit,
        int years,
        double interestRate)
    {
        var report = new StringBuilder();
        var amount = initialDeposit;

        for (var i = 1; i <= years; i++)
        {
            // Капитализация: проценты прибавляются к текущей сумме.
            amount *= 1 + interestRate / 100;

            // Инвариантная культура дает одинаковый формат на любом ПК.
            var formattedAmount = amount.ToString(
                "F2",
                CultureInfo.InvariantCulture);

            report.Append($"Год {i}: {formattedAmount} руб.");

            // После последней строки перенос не нужен.
            if (i < years)
            {
                report.Append('\n');
            }
        }

        return report.ToString();
    }

    /// <summary>
    /// Точка входа. Выводит расчет для 1000 руб. на 3 года под 10%.
    /// </summary>
    static void Main()
    {
        Console.WriteLine(CalculateInterest(1000, 3, 10));
    }
}
