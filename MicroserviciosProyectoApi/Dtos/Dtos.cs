using System.ComponentModel.DataAnnotations;
using Proyecto.Models;

namespace Proyecto.Dtos;

// ---------- Auth ----------
public class UserCredentials
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class StringAccessToken
{
    /// <summary>Aquí viaja el refresh token (mismo nombre que usa tu frontend actual).</summary>
    [Required] public string AccessToken { get; set; } = "";
}

public class RegisterRequest
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, EmailAddress, StringLength(190)] public string Email { get; set; } = "";
    [Required, MinLength(8)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmPassword { get; set; } = "";
    [Required] public DateTime? BirthDate { get; set; }
}

public record AuthResponse(string AccessToken, string RefreshToken, UserDto User);

// ---------- Usuarios ----------
public class CreateUserRequest : RegisterRequest
{
    public bool IsAdmin { get; set; }
}

public class UpdateUserRequest
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, EmailAddress, StringLength(190)] public string Email { get; set; } = "";
    [Required] public DateTime? BirthDate { get; set; }
    public bool IsAdmin { get; set; }

    /// <summary>Opcional: solo se cambia si se envía.</summary>
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
}

public class SetActiveRequest
{
    public bool IsActive { get; set; }
}

public class UserQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? Name { get; set; }
    public string? Email { get; set; }
    public DateTime? BirthDate { get; set; }
    public bool? IsAdmin { get; set; }
    public bool? HasRefreshToken { get; set; }
}

public record UserDto(
    int Id, string Name, string Email, DateTime BirthDate,
    bool IsAdmin, bool IsActive, bool HasRefreshToken,
    DateTime CreatedAt, DateTime UpdatedAt)
{
    public static UserDto From(User u, bool hasRefreshToken) =>
        new(u.Id, u.Name, u.Email, u.BirthDate, u.IsAdmin, u.IsActive, hasRefreshToken, u.CreatedAt, u.UpdatedAt);
}

public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);

// ---------- Archivos / directorios ----------
public class CreateFolderRequest
{
    [Required, StringLength(200)] public string Name { get; set; } = "";
    public int? ParentId { get; set; }
}

public class RenameRequest
{
    [Required, StringLength(200)] public string Name { get; set; } = "";
}

public class UploadFileRequest
{
    [Required] public int? FolderId { get; set; }
    [Required] public IFormFile File { get; set; } = null!;
}

public class ExplorerQuery
{
    public int? FolderId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? Name { get; set; }
    public string? Type { get; set; }
    public DateTime? Date { get; set; }
    public string? Owner { get; set; }
}

public class ExplorerItemDto
{
    public string Kind { get; set; } = "";          // "folder" | "file"
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Extension { get; set; }
    public long? Size { get; set; }
    public string? ContentType { get; set; }
    public int OwnerId { get; set; }
    public string OwnerName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int? ParentId { get; set; }              // carpeta contenedora
}

public record CurrentFolderDto(int Id, string Name, int? ParentId);

public record ExplorerResult(CurrentFolderDto? CurrentFolder, List<ExplorerItemDto> Items, int Total, int Page, int PageSize);
