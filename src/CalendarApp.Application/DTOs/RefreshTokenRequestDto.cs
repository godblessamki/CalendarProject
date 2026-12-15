namespace CalendarApp.Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class RefreshTokenRequestDto
{
    [Required(ErrorMessage = "The refresh token is required.")]
    public string RefreshToken { get; set; } = string.Empty;
}
