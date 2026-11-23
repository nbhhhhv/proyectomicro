using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Dtos;
using Proyecto.Models;
using Proyecto.Services;

namespace Proyecto.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ProyectoContext _db;
    private readonly TokenService _tokens;

    public AuthController(ProyectoContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(UserCredentials req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.Password))
            return Unauthorized(new { message = "Credenciales inválidas." });

        if (!user.IsActive)
            return StatusCode(403, new { message = "Tu cuenta está desactivada. Contacta a un administrador." });

        return Ok(await IssueTokensAsync(user));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        if (!IsValidBirthDate(req.BirthDate!.Value))
            return BadRequest(new { message = "Fecha de nacimiento inválida." });

        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Ya existe un usuario con ese correo." });

        _db.Users.Add(new User
        {
            Name = req.Name.Trim(),
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(req.Password),
            BirthDate = req.BirthDate.Value.Date,
            IsAdmin = false,   // siempre usuario común
            IsActive = false   // un administrador debe activarlo
        });
        await _db.SaveChangesAsync();

        return StatusCode(201, new { message = "Registro exitoso. Un administrador debe activar tu cuenta antes de que puedas ingresar." });
    }

    [HttpPost("getNewAccessToken")]
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(StringAccessToken req)
    {
        var userId = await _tokens.ValidateRefreshTokenAsync(req.AccessToken);
        if (userId == null) return Unauthorized(new { message = "Refresh token inválido o expirado." });

        var hash = TokenService.Hash(req.AccessToken);
        var stored = await _db.RefreshTokens.AnyAsync(r => r.UserId == userId && r.TokenHash == hash);
        if (!stored) return Unauthorized(new { message = "Refresh token revocado." });

        var user = await _db.Users.FindAsync(userId);
        if (user == null || !user.IsActive) return Unauthorized(new { message = "Usuario inactivo." });

        return Ok(await IssueTokensAsync(user));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var me = User.GetUserId();
        var row = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.UserId == me);
        if (row != null)
        {
            _db.RefreshTokens.Remove(row);
            await _db.SaveChangesAsync();
        }
        return NoContent();
    }

    // Genera un nuevo par de tokens e invalida el refresh token anterior (lo reemplaza).
    private async Task<AuthResponse> IssueTokensAsync(User user)
    {
        var access = _tokens.CreateAccessToken(user);
        var refresh = _tokens.CreateRefreshToken(user);
        var hash = TokenService.Hash(refresh);

        var row = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.UserId == user.Id);
        if (row == null)
            _db.RefreshTokens.Add(new RefreshToken { UserId = user.Id, TokenHash = hash, CreatedAt = DateTime.UtcNow });
        else
        {
            row.TokenHash = hash;
            row.CreatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();

        return new AuthResponse(access, refresh, UserDto.From(user, true));
    }

    internal static bool IsValidBirthDate(DateTime d) => d.Date <= DateTime.UtcNow.Date && d.Year >= 1900;
}
