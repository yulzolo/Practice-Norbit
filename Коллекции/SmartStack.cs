using System.Collections;

namespace SmartStackDemo;

/// <summary>
/// Умный стек на базе обычного массива с автоматическим расширением.
/// </summary>
/// <typeparam name="T">Тип элементов стека.</typeparam>
public class SmartStack<T> : IEnumerable<T>
{
    private const int DefaultCapacity = 4;

    private T[] _items;
    private int _count;

    /// <summary>
    /// Создает пустой стек с ёмкостью по умолчанию (4 элемента).
    /// </summary>
    public SmartStack()
        : this(DefaultCapacity)
    {
    }

    /// <summary>
    /// Создает пустой стек с указанной ёмкостью.
    /// </summary>
    /// <param name="capacity">Начальная ёмкость, не меньше нуля.</param>
    public SmartStack(int capacity)
    {
        if (capacity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                "Ёмкость не может быть отрицательной.");
        }

        _items = new T[capacity];
    }

    /// <summary>
    /// Создает стек и копирует в него элементы коллекции.
    /// Последний элемент коллекции становится вершиной стека.
    /// </summary>
    /// <param name="collection">Исходная коллекция.</param>
    public SmartStack(IEnumerable<T> collection)
        : this(GetInitialCapacity(collection))
    {
        PushRange(collection);
    }

    /// <summary>
    /// Количество элементов в стеке.
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// Ёмкость стека: длина внутреннего массива.
    /// </summary>
    public int Capacity => _items.Length;

    /// <summary>
    /// Доступ к элементу по глубине: 0 - вершина, Count - 1 - основание.
    /// </summary>
    /// <param name="depth">Глубина элемента.</param>
    public T this[int depth]
    {
        get
        {
            CheckDepth(depth);

            return _items[_count - 1 - depth];
        }
        set
        {
            CheckDepth(depth);

            _items[_count - 1 - depth] = value;
        }
    }

    /// <summary>
    /// Добавляет элемент на вершину стека.
    /// </summary>
    /// <param name="item">Добавляемый элемент.</param>
    public void Push(T item)
    {
        EnsureCapacity(_count + 1);

        _items[_count] = item;
        _count++;
    }

    /// <summary>
    /// Добавляет на вершину стека все элементы коллекции.
    /// Последний элемент коллекции становится вершиной стека.
    /// </summary>
    /// <param name="collection">Добавляемая коллекция.</param>
    public void PushRange(IEnumerable<T> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        // Если размер известен заранее, расширяем массив один раз.
        if (collection is ICollection<T> sized)
        {
            EnsureCapacity(_count + sized.Count);
        }

        foreach (var item in collection)
        {
            Push(item);
        }
    }

    /// <summary>
    /// Удаляет элемент с вершины стека и возвращает его.
    /// </summary>
    /// <returns>Элемент с вершины стека.</returns>
    /// <exception cref="InvalidOperationException">Стек пуст.</exception>
    public T Pop()
    {
        if (_count == 0)
        {
            throw new InvalidOperationException("Стек пуст.");
        }

        _count--;

        var item = _items[_count];

        // Обнуляем ячейку, чтобы не удерживать ссылку на объект.
        // Ёмкость массива при этом не уменьшается.
        _items[_count] = default!;

        return item;
    }

    /// <summary>
    /// Возвращает элемент с вершины стека, не удаляя его.
    /// </summary>
    /// <returns>Элемент с вершины стека.</returns>
    /// <exception cref="InvalidOperationException">Стек пуст.</exception>
    public T Peek()
    {
        if (_count == 0)
        {
            throw new InvalidOperationException("Стек пуст.");
        }

        return _items[_count - 1];
    }

    /// <summary>
    /// Проверяет, есть ли элемент в стеке.
    /// </summary>
    /// <param name="item">Искомый элемент.</param>
    /// <returns>true, если элемент найден.</returns>
    public bool Contains(T item)
    {
        var comparer = EqualityComparer<T>.Default;

        for (var i = 0; i < _count; i++)
        {
            if (comparer.Equals(_items[i], item))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Перебирает элементы от вершины стека к основанию.
    /// </summary>
    public IEnumerator<T> GetEnumerator()
    {
        for (var i = _count - 1; i >= 0; i--)
        {
            yield return _items[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Определяет начальную ёмкость для конструктора с коллекцией.
    /// </summary>
    private static int GetInitialCapacity(IEnumerable<T> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        return collection is ICollection<T> sized
            ? sized.Count
            : DefaultCapacity;
    }

    /// <summary>
    /// Расширяет массив (удвоением), пока в нем не хватает места.
    /// </summary>
    /// <param name="required">Необходимое число элементов.</param>
    private void EnsureCapacity(int required)
    {
        if (required <= _items.Length)
        {
            return;
        }

        // Нулевая ёмкость при удвоении не росла бы, поэтому начинаем с 4.
        var newCapacity = _items.Length == 0
            ? DefaultCapacity
            : _items.Length * 2;

        while (newCapacity < required)
        {
            newCapacity *= 2;
        }

        Array.Resize(ref _items, newCapacity);
    }

    /// <summary>
    /// Проверяет, что глубина попадает в границы стека.
    /// </summary>
    private void CheckDepth(int depth)
    {
        if (depth < 0 || depth >= _count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(depth),
                "Глубина выходит за границы стека.");
        }
    }
}
