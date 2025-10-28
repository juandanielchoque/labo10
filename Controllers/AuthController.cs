// Ruta: SistemaTickets.Api/Controllers/AuthController.cs

using Microsoft.AspNetCore.Mvc; // Para [ApiController], [Route], ControllerBase, [HttpPost], [FromBody], IActionResult, etc.
using SistemaTickets.Application.DTOs; // Para LoginRequestDto, RegisterRequestDto, LoginResponseDto
using SistemaTickets.Application.Interfaces; // Para IAuthService
using System; // Para Exception, ArgumentException
using System.Threading.Tasks; // Para Task

namespace SistemaTickets.Api.Controllers
{
    [ApiController] // Habilita comportamiento específico de API (ej: validación automática de DTOs)
    [Route("api/[controller]")] // Define la ruta base para este controlador: /api/Auth
    public class AuthController : ControllerBase // Clase base para controladores API
    {
        // Campo privado para guardar la instancia del servicio inyectado
        private readonly IAuthService _authService;

        // --- Constructor ---
        // El sistema de Inyección de Dependencias (DI) buscará un servicio registrado
        // como IAuthService y lo pasará automáticamente aquí.
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // --- Endpoint de Login ---
        // Responde a peticiones POST en /api/Auth/login
        [HttpPost("login")]
        // [FromBody] indica que los datos (LoginRequestDto) vienen en el cuerpo de la petición HTTP (normalmente JSON)
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            // [ApiController] ya valida el ModelState, pero podemos añadir lógica extra si quisiéramos.
            // if (!ModelState.IsValid) return BadRequest(ModelState); // Redundante con [ApiController]

            // Llama al método LoginAsync del servicio de aplicación
            var response = await _authService.LoginAsync(request);

            // Si el servicio devuelve null, las credenciales son incorrectas
            if (response == null)
            {
                // Devolvemos un 401 Unauthorized con un mensaje genérico
                return Unauthorized(new { message = "Nombre de usuario o contraseña incorrectos." });
            }

            // Si el login es exitoso, devolvemos un 200 OK con el LoginResponseDto (que contiene el token y datos del usuario)
            return Ok(response);
        }

        // --- Endpoint de Registro ---
        // Responde a peticiones POST en /api/Auth/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
        {
            // La validación del DTO (si tuviera atributos como [Required]) la hace [ApiController]
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState); // Devuelve detalles de los errores de validación
            }

            try
            {
                // Llama al método RegisterAsync del servicio de aplicación
                await _authService.RegisterAsync(request);

                // Si no hubo excepciones, el registro fue exitoso. Devolvemos 200 OK.
                // Podríamos devolver 201 Created si quisiéramos devolver la ubicación del nuevo usuario,
                // pero un OK con mensaje es suficiente para el registro.
                return Ok(new { message = "Usuario registrado exitosamente." });
            }
            // Capturamos la excepción específica si el usuario/email ya existe (lanzada desde AuthService)
            catch (ArgumentException ex)
            {
                // Devolvemos 400 Bad Request con el mensaje específico del error
                return BadRequest(new { message = ex.Message });
            }
            // Capturamos cualquier otro error inesperado durante el registro
            catch (Exception ex)
            {
                // Loggear el error real (ex) en un sistema de logs en producción
                Console.WriteLine($"Error inesperado en Register: {ex}"); // Log simple para depuración
                // Devolvemos un 500 Internal Server Error con un mensaje genérico
                return StatusCode(500, new { message = "Ocurrió un error inesperado durante el registro." });
            }
        }
    }
}