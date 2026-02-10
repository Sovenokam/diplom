/// <summary>
/// Интерфейс для вывода сообщений в консоль
/// </summary>
public interface IConsoleWriter
{
    /// <summary>
    /// Выводит сообщение в консоль
    /// </summary>
    void WriteToConsole(string message);

    /// <summary>
    /// Выводит ошибку в консоль
    /// </summary>
    void WriteErrorToConsole(string message);

    /// <summary>
    /// Очищает консоль
    /// </summary>
    void ClearConsole();
}
