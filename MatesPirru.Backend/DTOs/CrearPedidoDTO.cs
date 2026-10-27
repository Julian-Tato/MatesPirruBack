using MatesPirru.Backend.DTOs;

namespace MatesPirru.Backend.Models
{
    public class CrearPedidoDTO
    {
        // Datos de Contacto
        public string NombreCliente { get; set; } = string.Empty;
        public string EmailCliente { get; set; } = string.Empty;
        public string TelefonoCliente { get; set; } = string.Empty;

        // Datos de Envío / Retiro
        public string MetodoEntrega { get; set; } = string.Empty;
        public string DireccionEnvio { get; set; } = string.Empty;
        public string Barrio { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string CodigoPostal { get; set; } = string.Empty;

        // Datos de Pago
        public string MedioPago { get; set; } = string.Empty;
        public string? CbuOrigen { get; set; }
        public string? MontoEfectivo { get; set; }

        // El frontend nos manda una lista de los productos que eligió
        public List<CrearDetallePedidoDTO> Detalles { get; set; } = new List<CrearDetallePedidoDTO>();
    }
}
