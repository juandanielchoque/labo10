using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaTickets.Application.DTOs;
using SistemaTickets.Application.Interfaces;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using System.IdentityModel.Tokens.Jwt;
// Asegúrate de tener este using si GetTicketByIdAsync devuelve la entidad Ticket
// using SistemaTickets.Domain.Entities;

namespace SistemaTickets.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TicketsController : ControllerBase
    {
        private readonly ITicketService _ticketService;

        public TicketsController(ITicketService ticketService)
        {
            _ticketService = ticketService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateTicket([FromBody] TicketCreateDto ticketDto)
        {
            var userIdString = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return Unauthorized(new { message = "No se pudo identificar al usuario desde el token." });
            }

            try
            {
                // 1. Llama al servicio (obtiene la entidad creada)
                var createdTicketEntity = await _ticketService.CreateTicketAsync(ticketDto, userId);

                // --- ¡¡CORRECCIÓN AQUÍ!! ---
                // 2. Mapea la entidad a un DTO
                var createdTicketDto = new TicketDto
                {
                    TicketId = createdTicketEntity.TicketId,
                    Title = createdTicketEntity.Title,
                    Status = createdTicketEntity.Status.ToString(), // Convierte Enum a string
                    UserId = createdTicketEntity.UserId
                    // Puedes añadir más propiedades del Ticket al DTO si necesitas devolverlas
                };

                // 3. Devuelve el DTO en la respuesta
                return CreatedAtAction(
                    nameof(GetTicketById),                  // Nombre de la acción GET
                    new { id = createdTicketDto.TicketId }, // Parámetro de ruta para la acción GET
                    createdTicketDto                        // Objeto DTO devuelto en el cuerpo
                );
                // --- FIN DE LA CORRECCIÓN ---
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex) // Captura general con más detalle para depuración
            {
                // Es buena idea loggear el error completo en desarrollo/producción
                Console.WriteLine($"Error inesperado en CreateTicket: {ex}");
                return StatusCode(500, new { message = "Ocurrió un error al crear el ticket." });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetTicketById(Guid id)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(id); // ticket es la entidad

            if (ticket == null)
            {
                return NotFound(new { message = $"No se encontró el ticket con ID {id}." });
            }

            // Mapea la entidad a DTO (esto ya estaba bien)
            var ticketDto = new TicketDto
            {
                TicketId = ticket.TicketId,
                Title = ticket.Title,
                Status = ticket.Status.ToString(),
                UserId = ticket.UserId
            };
            return Ok(ticketDto); // Devuelve el DTO
        }
    }
}