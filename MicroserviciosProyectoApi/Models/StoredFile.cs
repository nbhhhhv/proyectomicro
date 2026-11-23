namespace Proyecto.Models;

public class StoredFile
{
    public int Id { get; set; }

    /// <summary>Nombre sin extensión.</summary>
    public string Name { get; set; } = "";

    /// <summary>Extensión con punto (ej. ".pdf") o vacío.</summary>
    public string Extension { get; set; } = "";

    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }

    /// <summary>Nombre del archivo físico dentro del volumen de almacenamiento.</summary>
    public string StoragePath { get; set; } = "";

    public int FolderId { get; set; }
    public Folder? Folder { get; set; }

    public int OwnerId { get; set; }
    public User? Owner { get; set; }

    public DateTime UploadedAt { get; set; }
}
