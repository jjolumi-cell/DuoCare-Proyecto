using Asp.Versioning;
using DuoCareAPI.Data;
using DuoCareAPI.Dtos;
using DuoCareAPI.Models;
using DuoCareAPI.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DuoCareAPI.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(AuthenticationSchemes = "Bearer")]
    public class AppointmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AppointmentsController> _logger;

        public AppointmentsController(ApplicationDbContext context, ILogger<AppointmentsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ================= CREATE (cita unica) =================
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] AppointmentDto dto)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al crear cita");
                return Unauthorized();
            }

            if (dto == null)
                return BadRequest("Datos de la cita inválidos.");

            if (userId == dto.ReceiverId)
                return BadRequest("El emisor y el receptor no pueden ser el mismo.");

            if (dto.Date <= DateTime.Now)
                return BadRequest("La cita no puede estar en el pasado.");

            if (dto.Latitude < -90 || dto.Latitude > 90 ||
                dto.Longitude < -180 || dto.Longitude > 180)
                return BadRequest("Coordenadas inválidas.");

            var receiver = await _context.Users.FindAsync(dto.ReceiverId);
            if (receiver == null)
                return BadRequest("El usuario receptor no existe.");

            var conflict = await _context.Appointments.AnyAsync(a =>
                a.Id != 0 &&
                (a.SenderId == userId || a.ReceiverId == userId ||
                 a.SenderId == dto.ReceiverId || a.ReceiverId == dto.ReceiverId) &&
                a.Date == dto.Date &&
                a.Status != AppointmentStatus.Rechazada);

            if (conflict)
                return BadRequest("Ya existe una cita en esa fecha.");

            // Kind (por defecto Entrega)
            var kind = AppointmentKind.Entrega;
            if (!string.IsNullOrWhiteSpace(dto.Kind) &&
                Enum.TryParse<AppointmentKind>(dto.Kind, true, out var parsedKind))
            {
                kind = parsedKind;
            }

            var appointment = new Appointment
            {
                Date = dto.Date,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                SenderId = userId,
                ReceiverId = dto.ReceiverId,
                Status = AppointmentStatus.Pendiente,
                CreatedBy = userId,
                Address = dto.Address,
                ReceiverEmail = receiver.Email ?? string.Empty,
                Kind = kind,
                SeriesId = string.Empty,
                IsDraft = false
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Cita creada para usuario {UserId} con receptor {ReceiverId}", userId, dto.ReceiverId);

            return Ok(MapToDto(appointment));
        }

        // ================= CREATE (Entrega + devolucion, 7 ddias por defecto) =================
        [HttpPost("pair")]
        public async Task<IActionResult> CreatePair([FromBody] AppointmentPairCreateDto dto)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al crear par de citas");
                return Unauthorized();
            }

            if (dto == null)
                return BadRequest("Datos inválidos.");

            if (userId == dto.ReceiverId)
                return BadRequest("El emisor y el receptor no pueden ser el mismo.");

            if (dto.Date <= DateTime.Now)
                return BadRequest("La cita no puede estar en el pasado.");

            if (dto.Latitude < -90 || dto.Latitude > 90 ||
                dto.Longitude < -180 || dto.Longitude > 180)
                return BadRequest("Coordenadas inválidas.");

            if (dto.ReturnAfterDays < 1 || dto.ReturnAfterDays > 60)
                return BadRequest("ReturnAfterDays inválido (1..60).");

            var otherUser = await _context.Users.FindAsync(dto.ReceiverId);
            if (otherUser == null)
                return BadRequest("El usuario receptor no existe.");

            var seriesId = Guid.NewGuid().ToString("N");

            // 1) Primera cita: ENTREGA (usuario actual -> otro)
            var first = new Appointment
            {
                Date = dto.Date,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                SenderId = userId,
                ReceiverId = dto.ReceiverId,
                Status = AppointmentStatus.Pendiente,
                CreatedBy = userId,
                Address = dto.Address,
                ReceiverEmail = otherUser.Email ?? string.Empty,
                Kind = AppointmentKind.Entrega,
                SeriesId = seriesId,
                IsDraft = false
            };

            // 2) Segunda cita: DEVOLUCION (otra part -> usuario actual) BORRADOR
            var returnDate = dto.Date.AddDays(dto.ReturnAfterDays);

            var currentUser = await _context.Users.FindAsync(userId);
            var currentEmail = currentUser?.Email ?? string.Empty;

            var second = new Appointment
            {
                Date = returnDate,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                SenderId = dto.ReceiverId, // swap
                ReceiverId = userId,
                Status = AppointmentStatus.Pendiente,
                CreatedBy = userId,        
                Address = dto.Address,     
                ReceiverEmail = currentEmail,
                Kind = AppointmentKind.Devolucion,
                SeriesId = seriesId,
                IsDraft = true
            };

            // Conflictos:
            // - Para first: comprobar fecha exacta
            // - Para second: también comprobar fecha exacta (returnDate)
            bool conflictFirst = await _context.Appointments.AnyAsync(a =>
                (a.SenderId == userId || a.ReceiverId == userId ||
                 a.SenderId == dto.ReceiverId || a.ReceiverId == dto.ReceiverId) &&
                a.Date == dto.Date &&
                a.Status != AppointmentStatus.Rechazada);

            if (conflictFirst)
                return BadRequest("Ya existe una cita en esa fecha (entrega).");

            bool conflictSecond = await _context.Appointments.AnyAsync(a =>
                (a.SenderId == userId || a.ReceiverId == userId ||
                 a.SenderId == dto.ReceiverId || a.ReceiverId == dto.ReceiverId) &&
                a.Date == returnDate &&
                a.Status != AppointmentStatus.Rechazada);

            if (conflictSecond)
                return BadRequest("Ya existe una cita en esa fecha (devolución).");

            _context.Appointments.Add(first);
            _context.Appointments.Add(second);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Par de citas creado para usuario {UserId} con receptor {ReceiverId}", userId, dto.ReceiverId);

            return Ok(new AppointmentPairResponseDto
            {
                First = MapToDto(first),
                Return = MapToDto(second)
            });
        }

        // ================= UPDATE (Edita hora, lugar) =================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] AppointmentUpdateDto dto)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al actualizar cita {AppointmentId}", id);
                return Unauthorized();
            }

            if (dto == null)
                return BadRequest("Datos inválidos.");

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound();

            // Permisos:
            // - si es borrador (IsDraft=true), permitimos que lo edite el receptor (quien lo configura)
            // - si no es borrador, permitimos al sender o admin
            bool isAdmin = User.IsInRole("Administrator");
            bool canEditDraft = appointment.IsDraft && appointment.ReceiverId == userId;
            bool canEditNormal = !appointment.IsDraft && (appointment.SenderId == userId || isAdmin);

            if (!canEditDraft && !canEditNormal)
            {
                _logger.LogWarning("Acceso denegado al actualizar cita {AppointmentId} por usuario {UserId}", id, userId);
                return Forbid();
            }

            if (dto.Date <= DateTime.Now)
                return BadRequest("La cita no puede estar en el pasado.");

            if (dto.Latitude < -90 || dto.Latitude > 90 ||
                dto.Longitude < -180 || dto.Longitude > 180)
                return BadRequest("Coordenadas inválidas.");

            // Conflictos (excluyendo esta cita):
            var conflict = await _context.Appointments.AnyAsync(a =>
                a.Id != appointment.Id &&
                (a.SenderId == appointment.SenderId || a.ReceiverId == appointment.SenderId ||
                 a.SenderId == appointment.ReceiverId || a.ReceiverId == appointment.ReceiverId) &&
                a.Date == dto.Date &&
                a.Status != AppointmentStatus.Rechazada);

            if (conflict)
                return BadRequest("Ya existe una cita en esa fecha.");

            appointment.Date = dto.Date;
            appointment.Latitude = dto.Latitude;
            appointment.Longitude = dto.Longitude;
            appointment.Address = dto.Address;

            // Si era borrador, al guardar queda ya finalizada (IsDraft=false)
            if (appointment.IsDraft)
                appointment.IsDraft = false;

            await _context.SaveChangesAsync();
            _logger.LogInformation("Cita {AppointmentId} actualizada por usuario {UserId}", id, userId);
            return Ok(MapToDto(appointment));
        }

        // ================= GET (porID) =================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al obtener cita {AppointmentId}", id);
                return Unauthorized();
            }

            var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id);
            if (appointment == null)
                return NotFound();

            if (appointment.SenderId != userId &&
                appointment.ReceiverId != userId &&
                !User.IsInRole("Administrator"))
            {
                _logger.LogWarning("Acceso denegado a cita {AppointmentId} por usuario {UserId}", id, userId);
                return Forbid();
            }

            // No marcar borradores como leídos automáticamente
            if (!appointment.IsDraft &&
                appointment.ReceiverId == userId &&
                appointment.Status == AppointmentStatus.Pendiente)
            {
                appointment.Status = AppointmentStatus.Leido;
                await _context.SaveChangesAsync();
            }

            return Ok(MapToDto(appointment));
        }

        // ================= GET (mis citas) =================
        [HttpGet("me")]
        public async Task<IActionResult> GetMine(int page = 1, int pageSize = 10)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al obtener mis citas");
                return Unauthorized();
            }

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 50) pageSize = 50;

            var query = _context.Appointments
                .Where(a => a.SenderId == userId || a.ReceiverId == userId)
                .OrderByDescending(a => a.Date);

            var total = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            foreach (var a in items)
            {
                // No marcar borradores como leídos
                if (!a.IsDraft && a.ReceiverId == userId && a.Status == AppointmentStatus.Pendiente)
                    a.Status = AppointmentStatus.Leido;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Citas obtenidas para usuario {UserId}, página {Page}", userId, page);

            return Ok(new
            {
                total,
                page,
                pageSize,
                data = items.Select(MapToDto)
            });
        }

        //PROBLEMAS EN LA APP MOVIL, DEJAMOS LOGICA DE ACEPTACION/RECHAZO/COMPLETAR....PARA FUTUROS CAMBIOS Y ACTUALIZACIONES
        // ================= ACCEPT===============
        [HttpPut("{id}/accept")]
        public async Task<IActionResult> Accept(int id)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al aceptar cita {AppointmentId}", id);
                return Unauthorized();
            }

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
            {
                _logger.LogWarning("Cita {AppointmentId} no encontrada al intentar aceptar", id);
                return NotFound();
            }

            if (appointment.ReceiverId != userId)
            {
                _logger.LogWarning("Acceso denegado al aceptar cita {AppointmentId} por usuario {UserId}", id, userId);
                return Forbid();
            }

            // No aceptar borradores
            if (appointment.IsDraft)
                return BadRequest("Esta cita aún está en borrador. Debe configurarse antes.");

            appointment.Status = AppointmentStatus.Aceptado;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Cita {AppointmentId} aceptada por usuario {UserId}", id, userId);

            return Ok(MapToDto(appointment));
        }

        // ================= REJECT=================
        [HttpPut("{id}/reject")]
        public async Task<IActionResult> Reject(int id)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al rechazar cita {AppointmentId}", id);
                return Unauthorized();
            }

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
            {
                _logger.LogWarning("Cita {AppointmentId} no encontrada al intentar rechazar", id);
                return NotFound();
            }

            if (appointment.ReceiverId != userId)
            {
                _logger.LogWarning("Acceso denegado al rechazar cita {AppointmentId} por usuario {UserId}", id, userId);
                return Forbid();
            }

            // No rechazar borradores
            if (appointment.IsDraft)
                return BadRequest("Esta cita aún está en borrador. Debe configurarse antes.");

            appointment.Status = AppointmentStatus.Rechazada;
            appointment.RejectedByUserId = userId;
            appointment.RejectedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            _logger.LogInformation("Cita {AppointmentId} rechazada por usuario {UserId}", id, userId);

            return Ok(MapToDto(appointment));
        }

        // ================= COMPLETE =================
        [HttpPut("{id}/complete")]
        public async Task<IActionResult> Complete(int id)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Acceso no autorizado al completar cita {AppointmentId}", id);
                return Unauthorized();
            }

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
            {
                _logger.LogWarning("Cita {AppointmentId} no encontrada al intentar completar", id);
                return NotFound();
            }

            if (appointment.SenderId != userId && appointment.ReceiverId != userId)
            {
                _logger.LogWarning("Acceso denegado al completar cita {AppointmentId} por usuario {UserId}", id, userId);
                return Forbid();
            }

            // No completar borradores
            if (appointment.IsDraft)
                return BadRequest("Esta cita aún está en borrador. Debe configurarse antes.");

            if (appointment.Status != AppointmentStatus.Aceptado)
                return BadRequest("Solo citas aceptadas.");

            appointment.Status = AppointmentStatus.Completado;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Cita {AppointmentId} completada por usuario {UserId}", id, userId);

            return Ok(MapToDto(appointment));
        }
        /*
        Posible futuro endpoint en caso de plantearse que se pudiera borrar una cita
        // ================= DELTE =================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound();

            if (appointment.SenderId != userId && !User.IsInRole("Administrator"))
                return Forbid();

            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();

            return NoContent();
        }
        */

        // ================= MAPPER =================
        private static AppointmentResponseDto MapToDto(Appointment a)
        {
            return new AppointmentResponseDto
            {
                Id = a.Id,
                Date = a.Date,
                Status = a.Status.ToString(),
                Latitude = a.Latitude,
                Longitude = a.Longitude,
                SenderId = a.SenderId,
                ReceiverId = a.ReceiverId,
                Address = a.Address,
                ReceiverEmail = a.ReceiverEmail,

                Kind = a.Kind.ToString(),
                SeriesId = a.SeriesId,
                IsDraft = a.IsDraft
            };
        }
    }
}