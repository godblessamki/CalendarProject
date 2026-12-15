namespace CalendarApp.Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class RefreshTokenRequestDto
{
    [Required(ErrorMessage = "Refresh token je povinný.")]
    public string RefreshToken { get; set; } = string.Empty;
}
