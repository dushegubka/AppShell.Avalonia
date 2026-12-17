namespace AppShell.Avalonia.Clinic.Access;

public sealed class Workplace
{
    private Workplace(Role role, string name, string clinician)
    {
        Role = role;
        Name = name;
        Clinician = clinician;
        Initials = string.Concat(clinician.Split(' ').Select(word => word[0]));
    }

    public Role Role { get; }
    public string Name { get; }
    public string Clinician { get; }
    public string Initials { get; }

    public static Workplace For(Role role) => All.First(item => item.Role == role);

    public static IReadOnlyList<Workplace> All { get; } =
    [
        new(Role.Psychiatrist, "Врач-психиатр", "Елена Воронова"),
        new(Role.Registrar, "Регистратор", "Ирина Белова"),
        new(Role.Psychologist, "Медицинский психолог", "Артём Мельников"),
        new(Role.Commission, "Комиссия психиатров", "Мария Левина"),
        new(Role.Nurse, "Медицинская сестра", "Софья Миронова"),
        new(Role.Head, "Заведующий отделением", "Виктор Смирнов"),
        new(Role.Chief, "Главный врач", "Лев Волков"),
        new(Role.Child, "Детский психиатр", "Алиса Громова"),
        new(Role.Therapist, "Психотерапевт", "Олег Давыдов"),
        new(Role.Social, "Социальный работник", "Анна Ларина"),
        new(Role.Statistician, "Медицинский статистик", "Глеб Анохин"),
        new(Role.Archivist, "Архивариус", "Нина Седова"),
        new(Role.Security, "Аудитор ИБ", "Павел Крылов"),
        new(Role.Administrator, "Администратор", "Максим Дроздов")
    ];
}
