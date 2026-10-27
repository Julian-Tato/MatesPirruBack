using System.ComponentModel.DataAnnotations.Schema;

namespace MatesPirru.Backend.Models
{
    // Usamos un Enum para los estados en lugar de un String suelto, 
    // así evitamos errores de tipeo al guardar "Enviado" o "Pendiente".
    public enum EstadoPedido
    {
        PendientePago,
        Pagado,
        Enviado,
        Entregado,
        Cancelado
    }

    public class Pedido
    {
        public int Id { get; set; }
        public int? IdUsuario { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;
        public int? IdCupon { get; set; } // Opcional, por si no usó cupón
        
        public EstadoPedido Estado { get; set; } = EstadoPedido.PendientePago;

        // --- 1. DATOS DE CONTACTO (Para coordinar por WhatsApp) ---
        public string NombreCliente { get; set; } = string.Empty;
        public string EmailCliente { get; set; } = string.Empty;
        public string TelefonoCliente { get; set; } = string.Empty;

        // --- 2. DATOS DE ENTREGA Y DIRECCIÓN ---
        public string MetodoEntrega { get; set; } = string.Empty; // "correo" o "retiro"
        public string DireccionEnvio { get; set; } = string.Empty; // Calle y número
        public string Barrio { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string CodigoPostal { get; set; } = string.Empty;

        // --- 3. DATOS DE PAGO ---
        public string MedioPago { get; set; } = string.Empty; // "transferencia", "mercadopago", "efectivo"
        public string? CbuOrigen { get; set; } // Por si paga con transferencia
        public string? MontoEfectivo { get; set; } // Por si paga en efectivo en el retiro
        public decimal MontoDescuento { get; set; }
        public decimal CostoEnvio { get; set; }
        public decimal Total { get; set; }

        // Propiedades de navegación
        [ForeignKey("IdUsuario")]
        public Usuario? Usuario { get; set; }

        // Esta es la magia: Un pedido contiene una LISTA de detalles
        public List<DetallePedido> Detalles { get; set; } = new List<DetallePedido>();
    }
}