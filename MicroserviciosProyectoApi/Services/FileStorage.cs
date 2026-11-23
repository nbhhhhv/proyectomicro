namespace Proyecto.Services;

/// <summary>Guarda los archivos físicos en disco (carpeta montada como volumen de Docker).</summary>
public class FileStorage
{
    private readonly string _root;

    public FileStorage(IConfiguration cfg)
    {
        _root = Path.GetFullPath(cfg["Storage:Path"] ?? "storage");
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct)
    {
        var stored = Guid.NewGuid().ToString("N");
        await using var stream = System.IO.File.Create(GetFullPath(stored));
        await file.CopyToAsync(stream, ct);
        return stored;
    }

    public string GetFullPath(string stored) => Path.Combine(_root, Path.GetFileName(stored));

    public void Delete(string stored)
    {
        var path = GetFullPath(stored);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
    }
}
