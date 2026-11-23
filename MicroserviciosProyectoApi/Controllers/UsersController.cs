using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Dtos;
using Proyecto.Models;
using Proyecto.Services;

namespace Proyecto.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "AdminOnly")]
public class UsersController : ControllerBase
{
    private readonly ProyectoContext _db;

    public UsersController(ProyectoContext db) => _db = db;

    // 2.4 Consultar usuarios (paginado + filtros por subcadena)
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] UserQuery q)
    {
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 100);

        var query = _db.Users.AsNoTracking().AsQueryable();

        var name = q.Name?.Trim();
        if (!string.IsNullOrEmpty(name)) query = query.Where(u => u.Name.Contains(name));

        var email = q.Email?.Trim();
        if (!string.IsNullOrEmpty(email)) query = query.Where(u => u.Email.Contains(email));

        if (q.BirthDate is DateTime bd)
        {
            var from = bd.Date;
            var to = from.AddDays(1);
            query = query.Where(u => u.BirthDate >= from && u.BirthDate < to);
        }

        if (q.IsAdmin is bool isAdmin) query = query.Where(u => u.IsAdmin == isAdmin);

        if (q.HasRefreshToken == true)
            query = query.Where(u => _db.RefreshTokens.Any(r => r.UserId == u.Id));
        else if (q.HasRefreshToken == false)
            query = query.Where(u => !_db.RefreshTokens.Any(r => r.UserId == u.Id));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(u => u.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(u => new UserDto(
                u.Id, u.Name, u.Email, u.BirthDate, u.IsAdmin, u.IsActive,
                _db.RefreshTokens.Any(r => r.UserId == u.Id),
                u.CreatedAt, u.UpdatedAt))
            .ToListAsync();

        return Ok(new PagedResult<UserDto>(items, total, page, size));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { message = "Usuario no encontrado." });
        var hasToken = await _db.RefreshTokens.AnyAsync(r => r.UserId == id);
        return Ok(UserDto.From(user, hasToken));
    }

    // 2.1 Crear usuarios
    [HttpPost]
    public async Task<IActionResult> Create(CreateUserRequest req)
    {
        if (!AuthController.IsValidBirthDate(req.BirthDate!.Value))
            return BadRequest(new { message = "Fecha de nacimiento inválida." });

        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Ya existe un usuario con ese correo." });

        var user = new User
        {
            Name = req.Name.Trim(),
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(req.Password),
            BirthDate = req.BirthDate.Value.Date,
            IsAdmin = req.IsAdmin,
            IsActive = true
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return StatusCode(201, UserDto.From(user, false));
    }

    // 2.2 Editar usuarios
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateUserRequest req)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { message = "Usuario no encontrado." });

        if (id == User.GetUserId() && !req.IsAdmin)
            return BadRequest(new { message = "Un administrador no puede revocarse su propio rol de administrador." });

        if (!AuthController.IsValidBirthDate(req.BirthDate!.Value))
            return BadRequest(new { message = "Fecha de nacimiento inválida." });

        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email && u.Id != id))
            return Conflict(new { message = "Ya existe un usuario con ese correo." });

        var passwordChanged = !string.IsNullOrEmpty(req.Password);
        if (passwordChanged)
        {
            if (req.Password!.Length < 8)
                return BadRequest(new { message = "La contraseña debe tener al menos 8 caracteres." });
            if (req.Password != req.ConfirmPassword)
                return BadRequest(new { message = "Las contraseñas no coinciden." });

            user.Password = BCrypt.Net.BCrypt.HashPassword(req.Password);

            // Cambiar la contraseña revoca el refresh token.
            var token = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.UserId == id);
            if (token != null) _db.RefreshTokens.Remove(token);
        }

        user.Name = req.Name.Trim();
        user.Email = email;
        user.BirthDate = req.BirthDate.Value.Date;
        user.IsAdmin = req.IsAdmin;

        await _db.SaveChangesAsync();

        var hasToken = await _db.RefreshTokens.AnyAsync(r => r.UserId == id);
        return Ok(UserDto.From(user, hasToken));
    }

    // 2.3 Activar / desactivar usuarios
    [HttpPatch("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, SetActiveRequest req)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { message = "Usuario no encontrado." });

        if (id == User.GetUserId() && !req.IsActive)
            return BadRequest(new { message = "Un administrador no puede desactivarse a sí mismo." });

        user.IsActive = req.IsActive;

        if (!req.IsActive)
        {
            // Al desactivar, su refresh token se revoca.
            var token = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.UserId == id);
            if (token != null) _db.RefreshTokens.Remove(token);
        }

        await _db.SaveChangesAsync();

        var hasToken = await _db.RefreshTokens.AnyAsync(r => r.UserId == id);
        return Ok(UserDto.From(user, hasToken));
    }

    // 2.5 Revocar refresh token de otro usuario
    [HttpDelete("{id:int}/refresh-token")]
    public async Task<IActionResult> RevokeRefreshToken(int id)
    {
        if (id == User.GetUserId())
            return BadRequest(new { message = "No puedes revocar tu propio Refresh Token." });

        var token = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.UserId == id);
        if (token == null) return NotFound(new { message = "El usuario no tiene un Refresh Token asignado." });

        _db.RefreshTokens.Remove(token);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
