using System.Text.RegularExpressions;

namespace WahlMirai.Web.Services;

/// <summary>
/// Validador compartido de complejidad de contraseñas para registro, recuperación y cambio de clave.
/// </summary>
public static partial class PasswordComplexityValidator
{
    public const int MinLength = 8;
    public const string ComplexityPattern = @"^(?=.*[A-Z])(?=.*[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?`~]).*$";

    [GeneratedRegex(@"[A-Z]")]
    private static partial Regex UppercaseRegex();

    [GeneratedRegex(@"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?`~]")]
    private static partial Regex SpecialCharRegex();

    public static (bool IsValid, string? ErrorMessage) Validate(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
            return (false, $"La nueva contraseña debe tener al menos {MinLength} caracteres.");

        if (!UppercaseRegex().IsMatch(password))
            return (false, "La nueva contraseña debe contener al menos una letra mayúscula.");

        if (!SpecialCharRegex().IsMatch(password))
            return (false, "La nueva contraseña debe contener al menos un símbolo especial (!@#$%...).");

        return (true, null);
    }
}
