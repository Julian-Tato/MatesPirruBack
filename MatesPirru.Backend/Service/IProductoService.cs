using MatesPirru.Backend.DTOs;
using MatesPirru.Backend.Models;

namespace MatesPirru.Backend.Service
{
    public interface IProductoService
    {
        Task<List<Producto>> ObtenerTodosAsync(bool? activo = true);
        Task<Producto?> ObtenerPorIdAsync(int id);
        Task<Producto> CrearProductoAsync(Producto nuevoProducto, List<IFormFile>? imagenes);
        Task<Producto> ActualizarProductoAsync(int id, Producto productoModificado, List<string>? imagenesExistentes, List<IFormFile>? nuevasImagenes);

        Task<bool> EliminarProductoAsync(int id);
        Task<RespuestaPaginada<Producto>> ObtenerPaginadosAsync(ProductoQueryParameters parametros);
    }
}
