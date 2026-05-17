using DuoCareAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace DuoCareAPI.Controllers;

[ApiController]
[Route("api/email")]
[Authorize(AuthenticationSchemes = "Bearer")]
public class EmailController : ControllerBase
{
    private readonly MailtrapEmailService _email;
    private readonly ILogger<EmailController> _logger;

    public EmailController(MailtrapEmailService email, ILogger<EmailController> logger)
    {
        _email = email;
        _logger = logger;
    }

    public class EmailRequest
    {
        public string To { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Message { get; set; } = "";
    }

    [HttpPost("send")]
    public async Task<IActionResult> Send([FromBody] EmailRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.To))
        {
            _logger.LogWarning("Intento de envío de email con destino vacío");
            return BadRequest("Destino vacío.");
        }

        await _email.SendEmailAsync(req.To, req.Subject, req.Message);
        _logger.LogInformation("Email enviado a {Recipient}", req.To);
        return Ok(new { success = true });
    }
}
