using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DuoCareAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace DuoCareAPI.Pages
{
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<User> _userManager;

        public ResetPasswordModel(UserManager<User> userManager)
        {
            _userManager = userManager;
        }

        [BindProperty]
        public string UserId { get; set; } = string.Empty;

        [BindProperty]
        public string Token { get; set; } = string.Empty;

        [BindProperty]
        public string NewPassword { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public void OnGet(string userId, string token)
        {
            UserId = userId;

            // El token llega en Base64Url, NO lo tocamos aqui
            Token = token;
        }

        public async Task<IActionResult> OnPost()
        {
            if (string.IsNullOrWhiteSpace(UserId) || string.IsNullOrWhiteSpace(Token))
            {
                Message = "Datos inválidos en la solicitud.";
                return Page();
            }

            var user = await _userManager.FindByIdAsync(UserId);
            if (user == null)
            {
                Message = "Usuario no válido.";
                return Page();
            }

            string decodedToken;
            try
            {
                // CORRECCIÓN CLAVE:
                // Base64UrlDecode -> token original de Identity
                decodedToken = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(Token)
                );
            }
            catch
            {
                Message = "Token inválido o malformado.";
                return Page();
            }

            var result = await _userManager.ResetPasswordAsync(
                user,
                decodedToken,
                NewPassword
            );

            if (!result.Succeeded)
            {
                // Mostrar el error real de Identity (muy útil)
                Message = string.Join(" | ", result.Errors.Select(e => e.Description));
                return Page();
            }

            Message = "Contraseña cambiada correctamente.";
            return Page();
        }
    }
}