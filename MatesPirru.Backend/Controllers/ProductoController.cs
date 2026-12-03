using Firebase.Storage;
using MatesPirru.Backend.DTOs;
using MatesPirru.Backend.Models;
using MatesPirru.Backend.Service;
using MatesPirru.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MatesPirru.Backend.Controllers
{
    // Esto le dice a internet cómo llegar acá: http://tu-pagina/api/productos
    [Route("api/[controller]")]
    [ApiController]
    public class ProductosController : ControllerBase
    {
        private readonly IProductoService _productoService;

        // El recepcionista recibe al cocinero (Inyección de dependencias)
        public ProductosController(IProductoService productoService)
        {
            _productoService = productoService;
        }

        // GET: api/productos (Para ver todos los mates)
        [HttpGet]
        public async Task<IActionResult> GetProductos([FromQuery] bool? activo = true)
        {
            // Le pasamos el filtro al servicio
            var productos = await _productoService.ObtenerTodosAsync(activo);
            return Ok(productos);
        }

        // [Authorize(Roles = "Admin")] // Protegemos el inventario total
        [Authorize(Roles = "Admin")]
        [HttpGet("admin")]
        public async Task<IActionResult> GetProductosAdmin()
        {
            // Al pasarle 'null' explícitamente, el servicio ignora el filtro y trae TODOS
            var productos = await _productoService.ObtenerTodosAsync(null);
            return Ok(productos);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetProducto(int id)
        {
            var producto = await _productoService.ObtenerPorIdAsync(id);

            if (producto == null)
                return NotFound(new { mensaje = "El mate no existe." }); // Devuelve código 404 (No encontrado)

            return Ok(producto); // Devuelve código 200 con los datos del mate
        }

        // POST: api/productos (Para crear un mate nuevo con su archivo de imagen usando DTO)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> CrearProducto(
        [FromForm] CrearProductoDto dto,
        [FromForm] List<IFormFile>? imagenes)
            {
                try
                {
                    var nuevoProducto = new Producto
                    {
                        Nombre = dto.Nombre,
                        Descripcion = dto.Descripcion,
                        Precio = dto.Precio,
                        Stock = dto.Stock,
                        IdCategoria = dto.IdCategoria,
                        Modelo = dto.Modelo,
                        Material = dto.Material,
                        Activo = dto.Activo
                    };

                    var productoCreado = await _productoService.CrearProductoAsync(nuevoProducto, imagenes);
                    return Ok(productoCreado);
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(ex.Message);
                }
            }

            [Authorize(Roles = "Admin")]
            [HttpPut("{id}")]
            [Consumes("multipart/form-data")]
            public async Task<IActionResult> ActualizarProducto(
             int id,
             [FromForm] CrearProductoDto dto,
             [FromForm] List<string>? imagenesExistentes,
             [FromForm] List<IFormFile>? nuevasImagenes)
                {
                    try
                    {
                        var productoModificado = new Producto
                        {
                            Id = id,
                            Nombre = dto.Nombre,
                            Descripcion = dto.Descripcion,
                            Precio = dto.Precio,
                            Stock = dto.Stock,
                            IdCategoria = dto.IdCategoria,
                            Modelo = dto.Modelo,
                            Material = dto.Material,
                            Activo = dto.Activo
                        };

                        var productoActualizado = await _productoService.ActualizarProductoAsync(
                            id,
                            productoModificado,
                            imagenesExistentes,
                            nuevasImagenes
                        );

                        return Ok(productoActualizado);
                    }
                    catch (Exception ex)
                    {
                        return NotFound(new { mensaje = ex.Message });
                    }
                }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarProducto(int id)
        {
            var exito = await _productoService.EliminarProductoAsync(id);

            if (!exito)
                return NotFound(new { mensaje = "No se encontró el mate para eliminar." });

            // Devuelve código 204 (No Content)
            return NoContent();
        }

        [HttpGet("paginados")]
        public async Task<IActionResult> GetProductosPaginados([FromQuery] ProductoQueryParameters parametros)
        {
            // Filtro de seguridad rápido para evitar que rompan la matemática con números negativos
            if (parametros.Pagina < 1) parametros.Pagina = 1;
            if (parametros.Limite < 1) parametros.Limite = 10;

            var resultado = await _productoService.ObtenerPaginadosAsync(parametros);
            return Ok(resultado);
        }

        private async Task<string> SubirImagenFirebaseAsync(IFormFile imagen)
        {
            var nombreArchivo = Guid.NewGuid().ToString() + Path.GetExtension(imagen.FileName);

            using (var stream = imagen.OpenReadStream())
            {
                var firebaseStorage = new FirebaseStorage("matespirru-b3300.firebasestorage.app");

                return await firebaseStorage
                    .Child("productos")
                    .Child(nombreArchivo)
                    .PutAsync(stream);
            }
        }
    }
}