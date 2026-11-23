namespace Proyecto.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    /// <summary>Hash de la contraseña (nunca el texto plano).</summary>
    public string Password { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Genera el hash (BCrypt con sal) de una contraseña.</summary>
    public static string GetHash(string password) => BCrypt.Net.BCrypt.HashPassword(password);

    /// <summary>Compara una contraseña contra el hash guardado.</summary>
    public static bool VerifyHash(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}
