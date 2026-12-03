using MatesPirru.Backend.Data;
using MatesPirru.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace MatesPirru.Backend.Service
{
    public class PedidoService : IPedidoService
    {
        private readonly AppDbContext _context;

        public PedidoService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Pedido> CrearPedidoAsync(int? idUsuario, CrearPedidoDTO pedidoData)
        {
            // 1. Iniciamos el esqueleto del pedido
            var nuevoPedido = new Pedido
            {
                IdUsuario = idUsuario,
                Fecha = DateTime.UtcNow,
                Estado = EstadoPedido.PendientePago, // Damos por hecho el pago OK por ahora
                Total = 0,
                CostoEnvio = 0,

                // Contacto
                NombreCliente = pedidoData.NombreCliente,
                EmailCliente = pedidoData.EmailCliente,
                TelefonoCliente = pedidoData.TelefonoCliente,

                // Envío
                MetodoEntrega = pedidoData.MetodoEntrega,
                DireccionEnvio = pedidoData.DireccionEnvio,
                Barrio = pedidoData.Barrio,
                Provincia = pedidoData.Provincia,
                CodigoPostal = pedidoData.CodigoPostal,

                // Pago
                MedioPago = pedidoData.MedioPago,
                CbuOrigen = pedidoData.CbuOrigen,
                MontoEfectivo = pedidoData.MontoEfectivo
            };

            // 2. Analizamos cada renglón del carrito
            foreach (var item in pedidoData.Detalles)
            {
                var producto = await _context.Productos.FindAsync(item.IdProducto);

                if (producto == null)
                    throw new Exception($"El producto con ID {item.IdProducto} no existe.");

                if (!producto.Activo)
                    throw new Exception($"El producto {producto.Nombre} ya no está disponible.");

                if (producto.Stock < item.Cantidad)
                    throw new Exception($"No hay suficiente stock para {producto.Nombre}. Stock disponible: {producto.Stock}");

                // 3. Congelamos el precio oficial y armamos el detalle
                var detalle = new DetallePedido
                {
                    IdProducto = item.IdProducto,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = producto.Precio // Sacamos el precio de la BD, no del cliente
                };

                // 4. Descontamos el stock
                producto.Stock -= item.Cantidad;

                nuevoPedido.Detalles.Add(detalle);
                nuevoPedido.Total += (detalle.Cantidad * detalle.PrecioUnitario);
            }

            nuevoPedido.Total += nuevoPedido.CostoEnvio;

            // 5. Guardamos todo junto (Entity Framework maneja la transacción entera automáticamente)
            _context.Pedidos.Add(nuevoPedido);
            await _context.SaveChangesAsync();

            return nuevoPedido;
        }

        public async Task<List<Pedido>> ObtenerPedidosPorUsuarioAsync(int idUsuario)
        {
            // Traemos los pedidos de la persona, incluyendo los detalles y el nombre de cada mate
            return await _context.Pedidos
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .Where(p => p.IdUsuario == idUsuario)
                .OrderByDescending(p => p.Fecha) // Los más recientes primero
                .ToListAsync();
        }

        public async Task<List<Pedido>> ObtenerTodosLosPedidosAsync()
        {
            // Traemos todos los pedidos de la base de datos
            return await _context.Pedidos
                .Include(p => p.Usuario) // ¡Clave para tener el NombreApellido del cliente!
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto) // Incluimos los mates comprados por si querés hacer el "Ver Detalle" después
                .OrderByDescending(p => p.Fecha) // Los más recientes primero
                .ToListAsync();
        }

        public async Task<bool> ActualizarEstadoPedidoAsync(int id, EstadoPedido nuevoEstado)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null) return false;

            // Bonus: si el admin cancela un pedido activo, devolvemos el stock automáticamente
            if (nuevoEstado == EstadoPedido.Cancelado && pedido.Estado != EstadoPedido.Cancelado)
            {
                foreach (var detalle in pedido.Detalles)
                {
                    var producto = await _context.Productos.FindAsync(detalle.IdProducto);
                    if (producto != null)
                    {
                        producto.Stock += detalle.Cantidad;
                    }
                }
            }

            pedido.Estado = nuevoEstado;
            await _context.SaveChangesAsync();
            return true;
        }

    }
}