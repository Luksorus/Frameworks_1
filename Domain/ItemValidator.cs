using Pr1.MinWebService.Errors;

namespace Pr1.MinWebService.Domain;

public static class ItemValidator
{
    public const int MaxNameLength = 80;

    public static (string Name, decimal Price) ValidateForCreate(CreateItemRequest request)
    {
        var name = NormalizeName(request.Name);
        ValidatePrice(request.Price);

        return (name, request.Price);
    }

    public static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationException("Поле name не должно быть пустым");

        var normalized = name.Trim();
        if (normalized.Length > MaxNameLength)
            throw new ValidationException($"Поле name не должно быть длиннее {MaxNameLength} символов");

        return normalized;
    }

    public static void ValidatePrice(decimal price)
    {
        if (price < 0)
            throw new ValidationException("Поле price не может быть отрицательным");
    }
}
