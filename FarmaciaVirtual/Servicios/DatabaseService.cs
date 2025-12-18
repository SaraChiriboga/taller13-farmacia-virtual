using FarmaciaVirtual.Modelos;
using SQLite;
using System;
using System.Collections.Generic;
using System.IO; // Necesario para manejar archivos
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FarmaciaVirtual.Servicios
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection _database;

        public async Task InitializeAsync()
        {
            if (_database is not null)
                return;

            // 👇 CAMBIO 1: Cambia el nombre a farmacia_v2.db
            // Al cambiar el nombre, se creará un archivo nuevo automáticamente con todas tus actualizaciones.
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "farmacia_v2.db");

            // 👇 CAMBIO 2: ¡BORRA ESTO! 
            // Elimina el bloque if(File.Exists...) { File.Delete... }
            // Ya no lo necesitamos porque cambiamos el nombre arriba.

            _database = new SQLiteAsyncConnection(dbPath);

            await _database.CreateTableAsync<Medicina>();
            await _database.CreateTableAsync<Factura>(); // Se creará con la columna Descuento
            await _database.CreateTableAsync<DetalleFactura>();

            await SeedDataAsync();
        }

        private async Task SeedDataAsync()
        {
            // Como acabamos de borrar la DB arriba, el count será 0 y entrará aquí
            var count = await _database.Table<Medicina>().CountAsync();
            if (count == 0)
            {
                var medicinas = new List<Medicina>
                {
                    new Medicina { Nombre = "Paracetamol", Precio = 2.50m, Descripcion = "Analgésico", Stock = 100 },
                    new Medicina { Nombre = "Ibuprofeno", Precio = 3.75m, Descripcion = "Antiinflamatorio", Stock = 80 },
                    new Medicina { Nombre = "Amoxicilina", Precio = 8.90m, Descripcion = "Antibiótico", Stock = 50 },
                    new Medicina { Nombre = "Aspirina", Precio = 1.85m, Descripcion = "Analgésico", Stock = 120 },
                    new Medicina { Nombre = "Omeprazol", Precio = 5.60m, Descripcion = "Protector gástrico", Stock = 60 },
                    // Tus nuevas medicinas:
                    new Medicina { Nombre = "Loratadina", Precio = 4.20m, Descripcion = "Antihistamínico", Stock = 70 },
                    new Medicina { Nombre = "Metformina", Precio = 6.50m, Descripcion = "Antidiabético", Stock = 40 }
                };

                await _database.InsertAllAsync(medicinas);
            }
        }

        public async Task<List<Medicina>> GetMedicinasAsync()
        {
            await InitializeAsync();
            return await _database.Table<Medicina>().ToListAsync();
        }

        public async Task<int> SaveFacturaAsync(Factura factura, List<Medicina> medicinas)
        {
            await InitializeAsync();
            await _database.InsertAsync(factura);

            var facturaId = factura.Id;

            foreach (var medicina in medicinas.Where(m => m.Cantidad > 0))
            {
                var detalle = new DetalleFactura
                {
                    FacturaId = facturaId,
                    MedicinaId = medicina.Id,
                    NombreMedicina = medicina.Nombre,
                    Precio = medicina.Precio,
                    Cantidad = medicina.Cantidad,
                    Subtotal = medicina.Subtotal
                };
                await _database.InsertAsync(detalle);
            }

            return facturaId;
        }

        public async Task<List<DetalleFactura>> GetDetalleFacturaAsync(int facturaId)
        {
            await InitializeAsync();
            return await _database.Table<DetalleFactura>()
                .Where(d => d.FacturaId == facturaId)
                .ToListAsync();
        }
    }
}