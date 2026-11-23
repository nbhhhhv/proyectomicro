namespace Proyecto.Models;

/// <summary>Relación usuario ↔ refresh token vigente (máximo uno por usuario).</summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }

    /// <summary>SHA-256 del refresh token (no se guarda el token en claro).</summary>
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
