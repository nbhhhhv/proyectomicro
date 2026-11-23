using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Dtos;
using Proyecto.Models;

namespace Proyecto.Controllers;

[ApiController]
[Route("api/explorer")]
[Authorize]
public class ExplorerController : ControllerBase
{
    private readonly ProyectoContext _db;

    public ExplorerController(ProyectoContext db) => _db = db;

    // 3.5 Consulta de archivos/directorios por directorio (paginada, con filtros)
    // folderId vacío = raíz del repositorio (solo contiene directorios).
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ExplorerQuery q)
    {
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 100);
        var skip = (page - 1) * size;

        Folder? current = null;
        if (q.FolderId != null)
        {
            var fid = q.FolderId;
            current = await _db.Folders.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fid);
            if (current == null) return NotFound(new { message = "Directorio no encontrado." });
        }

        var name = q.Name?.Trim();
        var owner = q.Owner?.Trim();
        var type = q.Type?.Trim().TrimStart('.');
        var parentId = q.FolderId;

        // ----- Directorios -----
        var folders = _db.Folders.AsNoTracking().Where(f => f.ParentId == parentId);
        if (!string.IsNullOrEmpty(type)) folders = folders.Where(f => false); // "tipo" solo aplica a archivos
        if (!string.IsNullOrEmpty(name)) folders = folders.Where(f => f.Name.Contains(name));
        if (!string.IsNullOrEmpty(owner)) folders = folders.Where(f => f.Owner!.Name.Contains(owner));
        if (q.Date is DateTime d1)
        {
            var from = d1.Date; var to = from.AddDays(1);
            folders = folders.Where(f => f.CreatedAt >= from && f.CreatedAt < to);
        }

        // ----- Archivos (solo existen dentro de un directorio) -----
        var files = current == null
            ? _db.StoredFiles.AsNoTracking().Where(f => false)
            : _db.StoredFiles.AsNoTracking().Where(f => f.FolderId == parentId);
        if (!string.IsNullOrEmpty(type)) files = files.Where(f => f.Extension.Contains(type));
        if (!string.IsNullOrEmpty(name)) files = files.Where(f => f.Name.Contains(name));
        if (!string.IsNullOrEmpty(owner)) files = files.Where(f => f.Owner!.Name.Contains(owner));
        if (q.Date is DateTime d2)
        {
            var from = d2.Date; var to = from.AddDays(1);
            files = files.Where(f => f.UploadedAt >= from && f.UploadedAt < to);
        }

        var totalFolders = await folders.CountAsync();
        var totalFiles = await files.CountAsync();

        // Primero los directorios, después los archivos, paginando sobre la unión.
        var items = await folders
            .OrderBy(f => f.Name)
            .Skip(skip)
            .Take(size)
            .Select(f => new ExplorerItemDto
            {
                Kind = "folder",
                Id = f.Id,
                Name = f.Name,
                OwnerId = f.OwnerId,
                OwnerName = f.Owner!.Name,
                CreatedAt = f.CreatedAt,
                ParentId = f.ParentId
            })
            .ToListAsync();

        var remaining = size - items.Count;
        if (remaining > 0)
        {
            var fileSkip = Math.Max(0, skip - totalFolders);
            var fileItems = await files
                .OrderBy(f => f.Name)
                .Skip(fileSkip)
                .Take(remaining)
                .Select(f => new ExplorerItemDto
                {
                    Kind = "file",
                    Id = f.Id,
                    Name = f.Name,
                    Extension = f.Extension,
                    Size = f.Size,
                    ContentType = f.ContentType,
                    OwnerId = f.OwnerId,
                    OwnerName = f.Owner!.Name,
                    CreatedAt = f.UploadedAt,
                    ParentId = f.FolderId
                })
                .ToListAsync();
            items.AddRange(fileItems);
        }

        var currentDto = current == null ? null : new CurrentFolderDto(current.Id, current.Name, current.ParentId);
        return Ok(new ExplorerResult(currentDto, items, totalFolders + totalFiles, page, size));
    }
}
