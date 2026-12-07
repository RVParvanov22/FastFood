using System.ComponentModel.DataAnnotations;

namespace FastFoodMVC.ViewModels;

public sealed class ProfileViewModel
{
    [Required, StringLength(50, MinimumLength = 2)]
    [Display(Name = "Потребителско име")]
    public string UserName { get; set; } = "";

    [Required, EmailAddress]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = "";

    [Phone]
    [Display(Name = "Телефон")]
    public string? PhoneNumber { get; set; }

    public string? ProfileImagePath { get; set; }
    public bool RemoveProfileImage { get; set; }
}
