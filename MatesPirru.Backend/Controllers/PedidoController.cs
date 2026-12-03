using MatesPirru.Backend.Models;
using MatesPirru.Backend.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MercadoPago.Config;
using MercadoPago.Client.Preference;
using MercadoPago.Resource.Preference;
using Microsoft.AspNetCore.RateLimiting;


namespace MatesPirru.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PedidosController : ControllerBase
    {
        private readonly IPedidoService _pedidoService;

        public PedidosController(IPedidoService pedidoService)
        {
            _pedidoService = pedidoService;
            
        }

        // POST: api/pedidos
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("PoliticaPedidos")]
        public async Task<IActionResult> CrearPedido([FromBody] CrearPedidoDTO pedidoData)
        {
            try
            {
                // Intentamos leer el ID del cliente si mandó su token, pero si es invitado queda en null
                int? usuarioId = null;
                var idClaim = User.FindFirst("id")?.Value;
                if (!string.IsNullOrEmpty(idClaim) && int.TryParse(idClaim, out int parsedId))
                {
                    usuarioId = parsedId;
                }

                // Mandamos a procesar la compra (con ID de usuario o con null para invitados)
                var nuevoPedido = await _pedidoService.CrearPedidoAsync(usuarioId, pedidoData);
                string initPoint = "";
                /*
                if (pedidoData.MedioPago == "mercadopago")
                {
                    var request = new PreferenceRequest
                    {
                        Items = new List<PreferenceItemRequest>
                        {
                            new PreferenceItemRequest
                            {
                                Title = $"Pedido Mates Pirru #{nuevoPedido.Id}",
                                Quantity = 1,
                                CurrencyId = "ARS",
                                UnitPrice = nuevoPedido.Total, // Cobramos el total de la orden
                            }
                        },
                        BackUrls = new PreferenceBackUrlsRequest
                        {
                            // Acá configurás a dónde vuelve el cliente después de pagar
                            Success = "http://localhost:5173/",
                            Failure = "http://localhost:5173/carrito",
                            Pending = "http://localhost:5173/"
                        },
                        AutoReturn = "approved"
                    };

                    var client = new PreferenceClient();
                    Preference preference = await client.CreateAsync(request);
                    initPoint = preference.InitPoint; // Este es el link al que lo vamos a redirigir
                }
                */
                return Ok(new
                {
                    mensaje = "¡Compra registrada!",
                    pedidoId = nuevoPedido.Id,
                    urlMercadoPago = initPoint
                });
            }
            catch (Exception ex)
            {
                // Si alguien intenta comprar sin stock, el Service lanza el error y lo atajamos acá
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // GET: api/pedidos/mis-pedidos
        [HttpGet("mis-pedidos")]
        public async Task<IActionResult> ObtenerMisPedidos()
        {
            var idClaim = User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(idClaim) || !int.TryParse(idClaim, out int usuarioId))
                return Unauthorized(new { mensaje = "Token inválido." });

            var misPedidos = await _pedidoService.ObtenerPedidosPorUsuarioAsync(usuarioId);
            return Ok(misPedidos);
        }

        [HttpGet("admin")]
        [Authorize(Roles = "Admin")] // Candado exclusivo: solo los administradores pasan
        public async Task<IActionResult> ObtenerPedidosAdmin()
        {
            try
            {
                var todosLosPedidos = await _pedidoService.ObtenerTodosLosPedidosAsync();
                return Ok(todosLosPedidos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = "Error al obtener los pedidos.", detalle = ex.Message });
            }
        }

        // PUT: api/pedidos/5/estado
        [HttpPut("{id}/estado")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ActualizarEstadoPedido(int id, [FromBody] int nuevoEstado)
        {
            if (!Enum.IsDefined(typeof(EstadoPedido), nuevoEstado))
                return BadRequest(new { mensaje = "El estado enviado no es válido." });

            var actualizado = await _pedidoService.ActualizarEstadoPedidoAsync(id, (EstadoPedido)nuevoEstado);

            if (!actualizado)
                return NotFound(new { mensaje = "No se encontró el pedido." });

            return Ok(new { mensaje = "Estado del pedido actualizado correctamente." });
        }
    }
}