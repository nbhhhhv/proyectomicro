namespace Proyecto.Models;

public class Folder
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public int? ParentId { get; set; }
    public Folder? Parent { get; set; }

    public int OwnerId { get; set; }
    public User? Owner { get; set; }

    public DateTime CreatedAt { get; set; }
}
