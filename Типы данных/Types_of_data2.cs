using System;

/// <summary>
/// Консольное приложение, которое рисует симметричный узор из X.
/// </summary>
class Program
{
    /// <summary>
    /// Печатает квадратный узор: в каждой строке две симметричные X.
    /// </summary>
    /// <param name="size">Размер стороны квадрата в символах.</param>
    static void Draw(int size)
    {
        // Целочисленное деление дает индекс центральной строки.
        var middleIndex = size / 2;

        for (var row = 0; row < size; row++)
        {
            // Чем дальше строка от центра, тем левее первая X.
            var leftPosition = Math.Abs(middleIndex - row);

            // Правая X зеркально отражает левую относительно центра.
            var rightPosition = size - 1 - leftPosition;

            for (var column = 0; column < size; column++)
            {
                // На рассчитанных позициях X, на остальных пробел.
                if (column == leftPosition || column == rightPosition)
                {
                    Console.Write("X");
                }
                else
                {
                    Console.Write(" ");
                }
            }

            // Строка готова, переходим к следующей.
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Точка входа. Рисует узор размером 5 на 5.
    /// </summary>
    static void Main()
    {
        Draw(5);
    }
}