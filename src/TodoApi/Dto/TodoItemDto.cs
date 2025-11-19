using System.ComponentModel.DataAnnotations;

namespace TodoApi.Dto;

public class TodoItemDto
{
    public long Id { get; set; }
    
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 200 characters.")]
    public string? Name { get; set; }
    
    public bool IsComplete { get; set; }
}