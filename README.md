# Fitness Tracker API

Веб-сервис учета тренировок и физической активности (ASP.NET Web API,
Entity Framework Core, SQLite, Swagger).

## Запуск

```
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
dotnet add package Swashbuckle.AspNetCore
dotnet run
```

После запуска откройте адрес из консоли с добавлением `/swagger`,
например `http://localhost:5000/swagger`. База `fitness.db` создается
автоматически при первом запуске и заполняется примерами.

## Ресурсы (REST)

| Ресурс | Методы |
|---|---|
| `/api/programs` | GET (список, фильтр `isActive`), GET `{id}`, POST, PUT `{id}`, DELETE `{id}` |
| `/api/exercises` | GET (фильтры `programId`, `isActive`), GET `{id}`, POST, PUT `{id}`, DELETE `{id}` |
| `/api/activities` | GET (все; `?date=гггг-мм-дд`; `?year=&month=`; `exerciseId`), GET `{id}`, POST, PUT `{id}`, DELETE `{id}` |
| `/api/activities/day-summary?date=` | сумма минут за день и цвет стикера |
| `/api/activities/month-summary?year=&month=` | стикеры по дням месяца |

## Правила

- Минут в активности: от 1 до 1440; за день суммарно не более 1440.
- Неактивное упражнение нельзя выбрать для новой активности.
- Если упражнение стало неактивным, заменить его в существующей активности нельзя.
- Для одного упражнения можно вводить несколько активностей.
- Программу с упражнениями и упражнение с активностями удалить нельзя (409).
- Стикер дня: меньше 30 минут - Yellow, от 30 до 90 - Green, больше 90 - Red.
