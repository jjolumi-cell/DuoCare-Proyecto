using DuoCareAPI.Dtos;
using DuoCareAPI.Models;
using DuoCareAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Asp.Versioning;

using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using System.Text.Encodings.Web;

namespace DuoCareAPI.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly JwtService _jwtService;
        private readonly MailtrapEmailService _email;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            JwtService jwtService,
            MailtrapEmailService email,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwtService = jwtService;
            _email = email;
            _logger = logger;
        }

        // ================= REGISTER =================
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            try
            {
                if (dto.Password != dto.ConfirmPassword)
                    return BadRequest("Las contraseñas no coinciden.");

                var user = new User
                {
                    UserName = dto.Email,
                    Email = dto.Email,
                    FullName = dto.FullName
                };

                var result = await _userManager.CreateAsync(user, dto.Password);
                if (!result.Succeeded)
                    return BadRequest(result.Errors);

                await _userManager.AddToRoleAsync(user, "User");

                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var confirmationUrl = $"{baseUrl}/api/auth/confirm-email?userId={user.Id}&token={encodedToken}";
                var safeUrl = HtmlEncoder.Default.Encode(confirmationUrl);

                await _email.SendEmailAsync(
                    user.Email!,
                    "Confirma tu cuenta",
                    $@"
Hola {user.FullName},<br><br>
Haz clic para confirmar tu cuenta:<br><br>
<a href=""{safeUrl}"" style=""display:inline-block;padding:12px 16px;background:#1a73e8;color:white;
text-decoration:none;border-radius:8px;font-weight:bold;"">Confirmar cuenta</a><br><br>
Si el botón no funciona, copia y pega este enlace:<br>
<span style=""word-break: break-all;"">{safeUrl}</span><br><br>"
                );

                return Ok("Usuario registrado correctamente. Revisa tu correo para confirmar la cuenta.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al registrar usuario");
                return StatusCode(500, "Error al registrar usuario.");
            }
        }

        // ================= CONFIRM EMAIL =================
        [HttpGet("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return BadRequest("Usuario no válido.");

                string decodedToken;
                try
                {
                    decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
                }
                catch
                {
                    return BadRequest("Token no válido o malformado.");
                }

                var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
                if (!result.Succeeded)
                    return BadRequest("Token no válido o expirado.");

                return Ok("Correo confirmado correctamente. Ya puedes iniciar sesión.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al confirmar email");
                return StatusCode(500, "Error al confirmar el email.");
            }
        }

        // ================= LOGIN =================
        [HttpPost("login")]
        [EnableRateLimiting("LoginRateLimit")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(dto.Email);
                if (user == null)
                    return Unauthorized("Credenciales incorrectas.");

                if (!user.EmailConfirmed)
                    return Unauthorized("Debes confirmar tu correo antes de iniciar sesión.");

                var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
                if (!result.Succeeded)
                    return Unauthorized("Credenciales incorrectas.");

                var jwt = await _jwtService.GenerateToken(user);

                return Ok(new
                {
                    token = jwt,
                    userId = user.Id,
                    email = user.Email,
                    fullName = user.FullName,
                    profilePhotoBase64 = user.ProfilePhotoBase64,
                    expires = DateTime.Now.AddHours(2)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al hacer login");
                return StatusCode(500, "Error al iniciar sesión.");
            }
        }

        // ================= FORGOT PASSWORD =================
        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(dto.Email);
                if (user == null)
                    return Ok("Si el correo existe, se enviará un enlace para restablecer la contraseña.");

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var resetUrl = $"{baseUrl}/reset-password?userId={user.Id}&token={encodedToken}";
                var safeUrl = HtmlEncoder.Default.Encode(resetUrl);

                await _email.SendEmailAsync(
                    user.Email!,
                    "Restablecer contraseña",
                    $@"
Hola {user.FullName},<br><br>
Haz clic aquí para restablecer tu contraseña:<br><br>
<a href=""{safeUrl}"" style=""display:inline-block;padding:12px 16px;background:#4CAF50;color:white;
text-decoration:none;border-radius:8px;font-weight:bold;"">Restablecer contraseña</a><br><br>
Si el botón no funciona, copia y pega este enlace:<br>
<span style=""word-break: break-all;"">{safeUrl}</span><br><br>"
                );

                return Ok("Si el correo existe, se enviará un enlace para restablecer la contraseña.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en forgot-password");
                return StatusCode(500, "Error al procesar la solicitud.");
            }
        }

        // ================= RESET PASSWORD (API) =================
        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(dto.UserId);
                if (user == null)
                    return BadRequest("Usuario no válido.");

                string decodedToken;
                try
                {
                    decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Token));
                }
                catch
                {
                    return BadRequest("Token no válido o malformado.");
                }

                var result = await _userManager.ResetPasswordAsync(user, decodedToken, dto.NewPassword);

                if (!result.Succeeded)
                    return BadRequest(string.Join(" | ", result.Errors.Select(e => e.Description)));

                return Ok("Contraseña restablecida correctamente.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en reset-password");
                return StatusCode(500, "Error al restablecer la contraseña.");
            }
        }

        [Authorize(AuthenticationSchemes = "Bearer")]
        [HttpPost("change-name")]
        public async Task<IActionResult> ChangeName([FromBody] ChangeNameRequest req)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (req == null || string.IsNullOrWhiteSpace(req.NewName) || req.NewName.Trim().Length < 2)
                return BadRequest("Nombre inválido.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return Unauthorized();

            user.FullName = req.NewName.Trim();
            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
                return BadRequest(string.Join(" | ", result.Errors.Select(e => e.Description)));

            return Ok(new { fullName = user.FullName });
        }

        [Authorize(AuthenticationSchemes = "Bearer")]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (req == null || string.IsNullOrWhiteSpace(req.CurrentPassword) || string.IsNullOrWhiteSpace(req.NewPassword))
                return BadRequest("Datos inválidos.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return Unauthorized();

            var result = await _userManager.ChangePasswordAsync(user, req.CurrentPassword, req.NewPassword);
            if (!result.Succeeded)
                return BadRequest(string.Join(" | ", result.Errors.Select(e => e.Description)));

            return Ok("Contraseña actualizada.");
        }

        [Authorize(AuthenticationSchemes = "Bearer")]
        [HttpPost("change-photo")]
        public async Task<IActionResult> ChangePhoto([FromBody] ChangePhotoRequest req)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (req == null || string.IsNullOrWhiteSpace(req.Base64Image))
                return BadRequest("Imagen inválida.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return Unauthorized();

            user.ProfilePhotoBase64 = req.Base64Image;
            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
                return BadRequest(string.Join(" | ", result.Errors.Select(e => e.Description)));

            return Ok("Foto actualizada.");
        }
    }
    public record ChangeNameRequest(string NewName);
    public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
    public record ChangePhotoRequest(string Base64Image);
}
