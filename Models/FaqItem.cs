namespace MiniELearning.Models;

using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class FaqItem
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "The 'Course' field is required.")]
    public int CourseId { get; set; }


    [ForeignKey(nameof(CourseId))]
    public Course? Course { get; set; }


    [Required(ErrorMessage ="The 'Question' field is Required.")]
    [StringLength(300, ErrorMessage = "The 'Question' field cannot exceed 300 characters.")]
    public string Question { get; set; } = string.Empty;


    [Required(ErrorMessage = "The 'Answer' field is Required.")]
    [StringLength(2000, ErrorMessage = "The 'Answer' field cannot exceed 2000 characters.")]
    public string Answer {  get; set; } = string.Empty;


    // Ordinea manuala in lista si in contextul AI
    public int SortOrder { get; set; } = 0;


    // Ultima modificare pentru verificare si context AI
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
