using MatesPirru.Backend.Data;
using MatesPirru.Backend.DTOs;
using MatesPirru.Backend.Models;
using MatesPirru.Backend.Service;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http; // Necesario para IFormFile
using System.IO; // Necesario para flujos de lectura de archivos
using Firebase.Storage; // Necesario para conectar con Firebase Storage

namespace MatesPirru.Backend.Services
{
    public class ProductoService : IProductoService
    {
        private readonly AppDbContext _context;

        public ProductoService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Producto>> ObtenerTodosAsync(bool? activo = true)
        {
            var query = _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Imagenes)
                .AsQueryable();

            if (activo.HasValue)
            {
                query = query.Where(p => p.Activo == activo.Value);
            }

            return await query.ToListAsync();
        }

        public async Task<Producto> CrearProductoAsync(Producto nuevoProducto, List<IFormFile>? imagenes)
        {
            if (nuevoProducto.Precio <= 0)
            {
                throw new ArgumentException("El precio del mate debe ser mayor a cero.");
            }

            nuevoProducto.Imagenes ??= new List<ImagenProducto>();

            if (imagenes != null && imagenes.Any())
            {
                foreach (var imagen in imagenes.Where(i => i.Length > 0))
                {
                    var urlDescarga = await SubirImagenFirebaseAsync(imagen);
                    nuevoProducto.Imagenes.Add(new ImagenProducto { Url = urlDescarga });
                }
            }

            _context.Productos.Add(nuevoProducto);
            await _context.SaveChangesAsync();

            return nuevoProducto;
        }

        // 1. BUSCAR POR ID
        public async Task<Producto?> ObtenerPorIdAsync(int id)
        {
            return await _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Imagenes)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        // 2. ACTUALIZAR
        public async Task<Producto> ActualizarProductoAsync(
     int id,
     Producto productoModificado,
     List<string>? imagenesExistentes,
     List<IFormFile>? nuevasImagenes)
        {
            var productoExistente = await _context.Productos
                .Include(p => p.Imagenes)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (productoExistente == null)
                throw new Exception("El producto que intentás modificar no existe.");

            if (!string.IsNullOrEmpty(productoModificado.Nombre))
                productoExistente.Nombre = productoModificado.Nombre;

            if (!string.IsNullOrEmpty(productoModificado.Descripcion))
                productoExistente.Descripcion = productoModificado.Descripcion;

            if (!string.IsNullOrEmpty(productoModificado.Modelo))
                productoExistente.Modelo = productoModificado.Modelo;

            if (!string.IsNullOrEmpty(productoModificado.Material))
                productoExistente.Material = productoModificado.Material;

            if (productoModificado.Precio > 0)
                productoExistente.Precio = productoModificado.Precio;

            productoExistente.Stock = productoModificado.Stock;
            productoExistente.IdCategoria = productoModificado.IdCategoria;
            productoExistente.Activo = productoModificado.Activo;

            // Armamos la lista final limpia de URLs
            var listaFinalImagenes = new List<ImagenProducto>();

            // 1. Conservamos solo las URLs reales existentes (descartamos cualquier Base64 viejo)
            if (imagenesExistentes != null)
            {
                foreach (var url in imagenesExistentes.Where(u => !string.IsNullOrWhiteSpace(u) && !u.StartsWith("data:")))
                {
                    listaFinalImagenes.Add(new ImagenProducto { Url = url });
                }
            }

            // 2. Subimos las fotos nuevas a Firebase Storage
            if (nuevasImagenes != null && nuevasImagenes.Any())
            {
                foreach (var imagen in nuevasImagenes.Where(i => i.Length > 0))
                {
                    var urlDescarga = await SubirImagenFirebaseAsync(imagen);
                    listaFinalImagenes.Add(new ImagenProducto { Url = urlDescarga });
                }
            }

            _context.RemoveRange(productoExistente.Imagenes);
            productoExistente.Imagenes = listaFinalImagenes;

            await _context.SaveChangesAsync();
            return await ObtenerPorIdAsync(id);
        }

        // 3. ELIMINAR
        public async Task<bool> EliminarProductoAsync(int id)
        {
            var productoExistente = await _context.Productos.FindAsync(id);
            if (productoExistente == null) return false;

            productoExistente.Activo = false;
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<RespuestaPaginada<Producto>> ObtenerPaginadosAsync(ProductoQueryParameters parametros)
        {
            var query = _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Imagenes)
                .AsQueryable();

            if (parametros.Activo.HasValue)
            {
                query = query.Where(p => p.Activo == parametros.Activo.Value);
            }

            if (parametros.IdCategoria.HasValue)
            {
                query = query.Where(p => p.IdCategoria == parametros.IdCategoria.Value);
            }

            if (!string.IsNullOrWhiteSpace(parametros.Buscar))
            {
                var busqueda = parametros.Buscar.ToLower();
                query = query.Where(p => p.Nombre.ToLower().Contains(busqueda) ||
                                         p.Modelo.ToLower().Contains(busqueda));
            }

            int totalItems = await query.CountAsync();
            int totalPaginas = (int)Math.Ceiling(totalItems / (double)parametros.Limite);

            var items = await query
                .Skip((parametros.Pagina - 1) * parametros.Limite)
                .Take(parametros.Limite)
                .ToListAsync();

            return new RespuestaPaginada<Producto>
            {
                Items = items,
                PaginaActual = parametros.Pagina,
                TotalPaginas = totalPaginas,
                TotalItems = totalItems
            };
        }

        private async Task<string> SubirImagenFirebaseAsync(IFormFile imagen)
        {
            var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(imagen.FileName).ToLowerInvariant();

            if (string.IsNullOrEmpty(extension) || !extensionesPermitidas.Contains(extension))
                throw new ArgumentException("Formato de imagen no válido. Solo se permiten archivos JPG, PNG o WEBP.");

            if (imagen.Length > 5 * 1024 * 1024)
                throw new ArgumentException("La imagen supera el tamaño máximo permitido de 5 MB.");

            var nombreArchivo = Guid.NewGuid().ToString() + extension;

            using var stream = imagen.OpenReadStream();
            var firebaseStorage = new FirebaseStorage("matespirru-b3300.firebasestorage.app");

            return await firebaseStorage
                .Child("productos")
                .Child(nombreArchivo)
                .PutAsync(stream);
        }
    }
}