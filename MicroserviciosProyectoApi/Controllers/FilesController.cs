using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Proyecto.Dtos;
using Proyecto.Models;
using Proyecto.Services;

namespace Proyecto.Controllers;

[ApiController]
[Route("api/files")]
[Authorize]
public class FilesController : ControllerBase
{
    private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly ProyectoContext _db;
    private readonly FileStorage _storage;

    public FilesController(ProyectoContext db, FileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    // 3.2 Subir archivos (solo dentro de un directorio, máx. 10 MB)
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromForm] UploadFileRequest req, CancellationToken ct)
    {
        var file = req.File;
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "El archivo está vacío." });
        if (file.Length > MaxFileSize)
            return StatusCode(413, new { message = "El archivo no puede pesar más de 10 MB." });

        var folderId = req.FolderId!.Value;
        if (!await _db.Folders.AnyAsync(f => f.Id == folderId))
            return NotFound(new { message = "El directorio no existe. Los archivos solo pueden subirse dentro de un directorio." });

        var original = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(original);
        var name = Path.GetFileNameWithoutExtension(original);
        if (string.IsNullOrEmpty(name)) { name = extension; extension = ""; } // ej. ".gitignore"
        if (!NameRules.IsValid(name))
            return BadRequest(new { message = "Nombre de archivo inválido." });

        if (await _db.StoredFiles.AnyAsync(f => f.FolderId == folderId && f.Name == name && f.Extension == extension))
            return Conflict(new { message = "Ya existe un archivo con ese nombre en el directorio." });

        if (!ContentTypes.TryGetContentType(original, out var contentType))
            contentType = "application/octet-stream";

        var stored = await _storage.SaveAsync(file, ct);

        var entity = new StoredFile
        {
            Name = name,
            Extension = extension,
            ContentType = contentType,
            Size = file.Length,
            StoragePath = stored,
            FolderId = folderId,
            OwnerId = User.GetUserId(),
            UploadedAt = DateTime.UtcNow
        };
        _db.StoredFiles.Add(entity);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            _storage.Delete(stored); // no dejar archivos huérfanos
            throw;
        }

        return StatusCode(201, new
        {
            entity.Id, entity.Name, entity.Extension, entity.Size,
            entity.ContentType, entity.FolderId, entity.OwnerId, entity.UploadedAt
        });
    }

    // 3.4 Cambiar el nombre (no la extensión)
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, RenameRequest req)
    {
        var file = await _db.StoredFiles.FindAsync(id);
        if (file == null) return NotFound(new { message = "Archivo no encontrado." });

        if (file.OwnerId != User.GetUserId() && !User.IsAdmin())
            return StatusCode(403, new { message = "Solo quien subió el archivo o un administrador pueden editarlo." });

        var name = req.Name.Trim();
        if (!NameRules.IsValid(name))
            return BadRequest(new { message = "Nombre de archivo inválido." });

        if (await _db.StoredFiles.AnyAsync(f =>
                f.FolderId == file.FolderId && f.Name == name && f.Extension == file.Extension && f.Id != id))
            return Conflict(new { message = "Ya existe un archivo con ese nombre en el directorio." });

        file.Name = name; // la extensión se conserva
        await _db.SaveChangesAsync();

        return Ok(new { file.Id, file.Name, file.Extension, file.Size, file.ContentType, file.FolderId, file.OwnerId, file.UploadedAt });
    }

    // 3.3 Eliminar archivos
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var file = await _db.StoredFiles.FindAsync(id);
        if (file == null) return NotFound(new { message = "Archivo no encontrado." });

        if (file.OwnerId != User.GetUserId() && !User.IsAdmin())
            return StatusCode(403, new { message = "Solo quien subió el archivo o un administrador pueden eliminarlo." });

        var stored = file.StoragePath;
        _db.StoredFiles.Remove(file);
        await _db.SaveChangesAsync();
        _storage.Delete(stored);

        return NoContent();
    }

    // 3.6 Descargar archivos (cualquier usuario autenticado)
    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id)
    {
        var file = await _db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
        if (file == null) return NotFound(new { message = "Archivo no encontrado." });

        var path = _storage.GetFullPath(file.StoragePath);
        if (!System.IO.File.Exists(path))
            return NotFound(new { message = "El archivo físico no existe en el almacenamiento." });

        return PhysicalFile(path, file.ContentType, file.Name + file.Extension);
    }
}
