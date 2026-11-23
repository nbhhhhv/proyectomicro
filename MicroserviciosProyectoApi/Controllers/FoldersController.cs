using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Dtos;
using Proyecto.Models;
using Proyecto.Services;

namespace Proyecto.Controllers;

[ApiController]
[Route("api/folders")]
[Authorize]
public class FoldersController : ControllerBase
{
    private readonly ProyectoContext _db;
    private readonly FileStorage _storage;

    public FoldersController(ProyectoContext db, FileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    // 3.1 Crear directorios
    [HttpPost]
    public async Task<IActionResult> Create(CreateFolderRequest req)
    {
        var name = req.Name.Trim();
        if (!NameRules.IsValid(name))
            return BadRequest(new { message = "Nombre de directorio inválido." });

        var parentId = req.ParentId;
        if (parentId != null && !await _db.Folders.AnyAsync(f => f.Id == parentId))
            return NotFound(new { message = "El directorio padre no existe." });

        if (await _db.Folders.AnyAsync(f => f.ParentId == parentId && f.Name == name))
            return Conflict(new { message = "Ya existe un directorio con ese nombre en este nivel." });

        var folder = new Folder
        {
            Name = name,
            ParentId = parentId,
            OwnerId = User.GetUserId(),
            CreatedAt = DateTime.UtcNow
        };
        _db.Folders.Add(folder);
        await _db.SaveChangesAsync();

        return StatusCode(201, new { folder.Id, folder.Name, folder.ParentId, folder.OwnerId, folder.CreatedAt });
    }

    // 3.4 Editar (renombrar) directorios
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, RenameRequest req)
    {
        var folder = await _db.Folders.FindAsync(id);
        if (folder == null) return NotFound(new { message = "Directorio no encontrado." });

        if (folder.OwnerId != User.GetUserId() && !User.IsAdmin())
            return StatusCode(403, new { message = "Solo el creador o un administrador pueden editar este directorio." });

        var name = req.Name.Trim();
        if (!NameRules.IsValid(name))
            return BadRequest(new { message = "Nombre de directorio inválido." });

        if (await _db.Folders.AnyAsync(f => f.ParentId == folder.ParentId && f.Name == name && f.Id != id))
            return Conflict(new { message = "Ya existe un directorio con ese nombre en este nivel." });

        folder.Name = name;
        await _db.SaveChangesAsync();
        return Ok(new { folder.Id, folder.Name, folder.ParentId, folder.OwnerId, folder.CreatedAt });
    }

    // 3.3 Eliminar directorios
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var folder = await _db.Folders.FindAsync(id);
        if (folder == null) return NotFound(new { message = "Directorio no encontrado." });

        var isAdmin = User.IsAdmin();
        if (folder.OwnerId != User.GetUserId() && !isAdmin)
            return StatusCode(403, new { message = "Solo el creador o un administrador pueden eliminar este directorio." });

        var hasContent = await _db.Folders.AnyAsync(f => f.ParentId == id)
                         || await _db.StoredFiles.AnyAsync(f => f.FolderId == id);

        if (hasContent && !isAdmin)
            return Conflict(new { message = "El directorio no está vacío." });

        // Administrador: eliminación recursiva (el borrado de filas lo hace la BD en cascada).
        var filesToDelete = new List<string>();
        if (hasContent)
        {
            var ids = new List<int> { id };
            var frontier = new List<int> { id };
            while (frontier.Count > 0)
            {
                var current = frontier;
                var next = await _db.Folders
                    .Where(f => f.ParentId != null && current.Contains(f.ParentId.Value))
                    .Select(f => f.Id)
                    .ToListAsync();
                ids.AddRange(next);
                frontier = next;
            }

            filesToDelete = await _db.StoredFiles
                .Where(f => ids.Contains(f.FolderId))
                .Select(f => f.StoragePath)
                .ToListAsync();
        }

        _db.Folders.Remove(folder);
        await _db.SaveChangesAsync();

        foreach (var path in filesToDelete) _storage.Delete(path);

        return NoContent();
    }
}
