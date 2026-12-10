using SQLite;
using FastFoodApp.Models;
using System.Globalization;

namespace FastFoodApp.Services;

public class DatabaseService
{
    private SQLiteAsyncConnection _database;
    private bool _isInitialized = false;

    private async Task Init()
    {
        if (_isInitialized && _database != null)
            return;

        try
        {
            var databasePath = Path.Combine(FileSystem.AppDataDirectory, "FastFoodBusiness.db3");
            _database = new SQLiteAsyncConnection(databasePath);

            // Creación automática de todas las tablas
            await _database.CreateTableAsync<User>();
            await _database.CreateTableAsync<PlatoMenu>();
            await _database.CreateTableAsync<Categoria>();
            await _database.CreateTableAsync<InventoryItem>();
            await _database.CreateTableAsync<Recipe>();
            await _database.CreateTableAsync<Purchase>();
            await _database.CreateTableAsync<PurchaseDetail>();
            await _database.CreateTableAsync<Order>();
            await _database.CreateTableAsync<OrderDetail>();
            await _database.CreateTableAsync<PurchaseItem>();

            // Migración segura para bases de datos ya existentes (agrega columnas nuevas si faltan)
            foreach (var sql in new[]
            {
                "ALTER TABLE Purchase ADD COLUMN TotalVES REAL DEFAULT 0",
                "ALTER TABLE PurchaseItem ADD COLUMN TasaCambioVES REAL DEFAULT 1",
                "ALTER TABLE PurchaseItem ADD COLUMN TotalVES REAL DEFAULT 0",
                "ALTER TABLE OrderDetail ADD COLUMN CostoEstimadoVES REAL DEFAULT 0",
                "ALTER TABLE OrderDetail ADD COLUMN TasaCambioVES REAL DEFAULT 1"
            })
            {
                try { await _database.ExecuteAsync(sql); }
                catch { /* La columna ya existe en la tabla */ }
            }

            // Crear usuario Administrador por defecto si la tabla está vacía
            var adminCheck = await _database.Table<User>().CountAsync();
            if (adminCheck == 0)
            {
                await _database.InsertAsync(new User
                {
                    Nombre = "Administrador",
                    Correo = "admin@foodapp.com",
                    Password = "123",
                    Rol = "Admin"
                });
            }

            // Crear categorías iniciales si la tabla está vacía
            var catCheck = await _database.Table<Categoria>().CountAsync();
            if (catCheck == 0)
            {
                await _database.InsertAllAsync(new[]
                {
                    new Categoria { Nombre = "Salchipapas" },
                    new Categoria { Nombre = "Pollo a la broaster" },
                    new Categoria { Nombre = "Pollo Horneado" },
                    new Categoria { Nombre = "Carnes" },
                    new Categoria { Nombre = "Cochino Frito" },
                    new Categoria { Nombre = "Pernil" },
                    new Categoria { Nombre = "Hamburguesas" },
                    new Categoria { Nombre = "Cachapas" },
                    new Categoria { Nombre = "Perros Calientes" },
                    new Categoria { Nombre = "Bebidas" }
                });
            }

            _isInitialized = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error inicializando la BD: {ex.Message}");
        }
    }

    // ==================== USUARIOS ====================
    public async Task<User> LoginAsync(string correo, string password)
    {
        await Init();
        return await _database.Table<User>()
                              .Where(u => u.Correo == correo && u.Password == password)
                              .FirstOrDefaultAsync();
    }

    public async Task<User?> ValidateUserAsync(string usuario, string clave)
    {
        await Init();

        string entrada = (usuario ?? string.Empty).Trim();
        string pass = clave ?? string.Empty;

        var usuarios = await _database.Table<User>().ToListAsync();
        return usuarios.FirstOrDefault(u =>
            (string.Equals(u.Correo?.Trim(), entrada, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(u.Nombre?.Trim(), entrada, StringComparison.OrdinalIgnoreCase)) &&
            u.Password == pass);
    }

    public async Task<bool> EmailExistsAsync(string correo)
    {
        await Init();
        var correoNormalizado = (correo ?? string.Empty).Trim().ToLowerInvariant();
        var existing = await _database.Table<User>()
                                      .Where(u => u.Correo.ToLower() == correoNormalizado)
                                      .FirstOrDefaultAsync();
        return existing != null;
    }

    public async Task<(bool Success, string Message)> RegisterUserAsync(string nombre, string correo, string password, string rol = "Cajero")
    {
        await Init();

        nombre = nombre?.Trim() ?? string.Empty;
        correo = correo?.Trim().ToLowerInvariant() ?? string.Empty;
        password = password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(password))
            return (false, "Completa nombre, correo y contraseña.");

        if (password.Length < 4)
            return (false, "La contraseña debe tener al menos 4 caracteres.");

        if (await EmailExistsAsync(correo))
            return (false, "Ese correo ya está registrado.");

        var newUser = new User
        {
            Nombre = nombre,
            Correo = correo,
            Password = password,
            Rol = string.IsNullOrWhiteSpace(rol) ? "Cajero" : rol.Trim()
        };

        await _database.InsertAsync(newUser);
        return (true, "Usuario registrado correctamente.");
    }

    public async Task<(bool Success, string Message)> ResetPasswordAsync(string correo, string nombre, string newPassword)
    {
        await Init();

        correo = correo?.Trim().ToLowerInvariant() ?? string.Empty;
        nombre = nombre?.Trim() ?? string.Empty;
        newPassword = newPassword ?? string.Empty;

        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(newPassword))
            return (false, "Completa el correo, el nombre registrado y la nueva contraseña.");

        if (newPassword.Length < 4)
            return (false, "La nueva contraseña debe tener al menos 4 caracteres.");

        var user = await _database.Table<User>()
                                  .Where(u => u.Correo.ToLower() == correo)
                                  .FirstOrDefaultAsync();

        if (user == null || !string.Equals(user.Nombre?.Trim(), nombre, StringComparison.OrdinalIgnoreCase))
            return (false, "No se encontró un usuario que coincida con ese correo y nombre.");

        user.Password = newPassword;
        await _database.UpdateAsync(user);
        return (true, "Contraseña actualizada correctamente.");
    }

    // ==================== MENÚ Y CATEGORÍAS ====================
    public async Task<int> SavePlatoAsync(PlatoMenu plato)
    {
        await Init();
        if (plato.Id != 0)
            return await _database.UpdateAsync(plato);
        else
            return await _database.InsertAsync(plato);
    }

    public async Task<int> DeletePlatoAsync(PlatoMenu plato)
    {
        await Init();
        return await _database.DeleteAsync(plato);
    }

    public async Task<List<PlatoMenu>> GetPlatosAsync()
    {
        await Init();
        return await _database.Table<PlatoMenu>().ToListAsync();
    }

    public async Task<List<PlatoMenu>> GetMenuItemsAsync() => await GetPlatosAsync();

    public async Task<List<Categoria>> GetCategoriasAsync()
    {
        await Init();
        return await _database.Table<Categoria>().ToListAsync();
    }

    public async Task<int> SaveCategoriaAsync(Categoria categoria)
    {
        await Init();
        if (categoria.Id != 0)
            return await _database.UpdateAsync(categoria);
        else
            return await _database.InsertAsync(categoria);
    }

    public async Task<int> DeleteCategoriaAsync(Categoria categoria)
    {
        await Init();
        return await _database.DeleteAsync(categoria);
    }

    // ==================== INVENTARIO ====================
    public async Task<List<InventoryItem>> GetInventoryItemsAsync()
    {
        await Init();
        return await _database.Table<InventoryItem>().ToListAsync();
    }

    public async Task<InventoryItem?> GetInventoryItemByIdAsync(int id)
    {
        await Init();
        return await _database.Table<InventoryItem>()
            .Where(i => i.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<int> SaveInventoryItemAsync(InventoryItem item)
    {
        await Init();
        if (item.Id != 0)
            return await _database.UpdateAsync(item);
        else
            return await _database.InsertAsync(item);
    }

    public async Task<int> UpdateInventoryItemAsync(InventoryItem item)
    {
        await Init();
        return await _database.UpdateAsync(item);
    }

    public async Task<int> DeleteInventoryItemAsync(InventoryItem item)
    {
        await Init();
        return await _database.DeleteAsync(item);
    }

    // ==================== COMPRAS (CON TASA Y MONTO EN BOLÍVARES) ====================
    public async Task<(bool Success, string Message)> RegistrarCompraConTasaAsync(
        int ingredientId,
        decimal quantity,
        decimal costoUsd,
        decimal tasaCambioVes)
    {
        await Init();

        if (_database == null)
            return (false, "No se pudo inicializar la conexión con SQLite.");

        if (quantity <= 0m)
            return (false, "La cantidad debe ser mayor que 0.");

        if (costoUsd <= 0m)
            return (false, "El costo en dólares debe ser mayor que 0.");

        decimal tasaSegura = tasaCambioVes > 0m ? tasaCambioVes : 1m;
        DateTime ahora = DateTime.Now;

        var inventoryItem = await _database.Table<InventoryItem>()
                                           .Where(i => i.Id == ingredientId)
                                           .FirstOrDefaultAsync();

        if (inventoryItem == null)
            return (false, $"No se encontró el insumo con ID {ingredientId} en el inventario.");

        try
        {
            // Regla acordada: Dólares × Tasa del día = Bolívares
            decimal totalVes = costoUsd * tasaSegura;

            var compraHeader = new Purchase
            {
                Fecha = ahora,
                TotalUSD = costoUsd,
                TasaCambioVES = tasaSegura,
                TotalVES = totalVes
            };
            await _database.InsertAsync(compraHeader);

            var purchaseItem = new PurchaseItem
            {
                IngredientId = ingredientId,
                IngredientName = inventoryItem.Nombre,
                QuantityPurchased = quantity,
                UnitCost = costoUsd,
                TotalCost = costoUsd,
                TasaCambioVES = tasaSegura,
                TotalVES = totalVes,
                PurchaseDate = ahora
            };
            int filas = await _database.InsertAsync(purchaseItem);

            inventoryItem.StockActual += (float)quantity;
            await _database.UpdateAsync(inventoryItem);

            if (filas <= 0)
                return (false, "SQLite no insertó el registro en PurchaseItem.");

            return (true, $"Compra guardada: {inventoryItem.Nombre} (+{quantity:0.##} {inventoryItem.UnidadMedida}) • ${costoUsd:F2} USD / Bs. {totalVes:F2}.");
        }
        catch (Exception ex)
        {
            return (false, $"Error al guardar compra en SQLite: {ex.Message}");
        }
    }

    public async Task RegisterPurchaseAsync(
        int ingredientId,
        decimal quantity,
        decimal montoOrUnitCost,
        decimal? tasaDelDiaCompra = null,
        bool montoEsTotalEnBolivares = false)
    {
        decimal tasaSegura = (tasaDelDiaCompra.HasValue && tasaDelDiaCompra.Value > 0m)
            ? tasaDelDiaCompra.Value
            : 1m;

        decimal costoUsd = montoEsTotalEnBolivares
            ? (montoOrUnitCost / tasaSegura)
            : montoOrUnitCost;

        await RegistrarCompraConTasaAsync(ingredientId, quantity, costoUsd, tasaSegura);
    }

    public async Task<List<PurchaseItem>> GetPurchasesAsync()
    {
        await Init();
        return await _database.Table<PurchaseItem>().OrderByDescending(p => p.PurchaseDate).ToListAsync();
    }

    public async Task<List<Purchase>> GetPurchaseHeadersAsync()
    {
        await Init();
        return await _database.Table<Purchase>().OrderByDescending(p => p.Fecha).ToListAsync();
    }

    // ==================== RECETAS ====================
    public async Task<List<Recipe>> GetAllRecipesAsync()
    {
        await Init();
        return await _database.Table<Recipe>().ToListAsync();
    }

    public async Task<List<Recipe>> GetRecipesByMenuItemIdAsync(int menuItemId)
    {
        await Init();
        return await _database.Table<Recipe>()
            .Where(r => r.MenuItemId == menuItemId)
            .ToListAsync();
    }

    public async Task<int> SaveRecipeAsync(Recipe recipe)
    {
        await Init();
        if (recipe.Id != 0)
            return await _database.UpdateAsync(recipe);

        return await _database.InsertAsync(recipe);
    }

    public async Task<int> DeleteRecipeAsync(Recipe recipe)
    {
        await Init();
        return await _database.DeleteAsync(recipe);
    }

    // ==================== CÁLCULO DE COSTO DE RECETA EN BOLÍVARES ====================
    private static decimal CalcularCostoUnitarioInsumoBs(IEnumerable<PurchaseItem> comprasInsumo, decimal tasaRespaldo)
    {
        var validas = comprasInsumo
            .Where(c => c.QuantityPurchased > 0m && (c.TotalVES > 0m || c.TotalCost > 0m || c.UnitCost > 0m))
            .OrderByDescending(c => c.PurchaseDate)
            .ToList();

        if (validas.Count == 0)
            return 0m;

        // Costo promedio ponderado por unidad comprada en Bs. usando la tasa de cada compra
        decimal sumaTotalBs = 0m;
        decimal sumaCantidad = 0m;

        foreach (var c in validas)
        {
            decimal tasaCompra = c.TasaCambioVES > 0m ? c.TasaCambioVES : tasaRespaldo;
            decimal montoCompraBs = c.TotalVES > 0m
                ? c.TotalVES
                : (c.TotalCost > 0m ? c.TotalCost : c.UnitCost) * tasaCompra;

            sumaTotalBs += montoCompraBs;
            sumaCantidad += c.QuantityPurchased;
        }

        return sumaCantidad > 0m ? (sumaTotalBs / sumaCantidad) : 0m;
    }

    public async Task<(decimal CostoLineaBs, string Diagnostico)> CalcularCostoEstimadoConDiagnosticoAsync(
        int menuItemId,
        int cantidadPlatos,
        decimal tasaRespaldo = 1m)
    {
        await Init();

        if (cantidadPlatos <= 0)
            return (0m, "Cantidad <= 0");

        decimal tasaSegura = tasaRespaldo > 0m ? tasaRespaldo : 1m;
        var recetas = await GetRecipesByMenuItemIdAsync(menuItemId);
        if (recetas.Count == 0)
            return (0m, $"El plato ID {menuItemId} no tiene ingredientes en Recipe.");

        var compras = await GetPurchasesAsync();
        decimal costoUnitarioPlatoBs = 0m;
        var sinCompras = new List<int>();

        foreach (var receta in recetas)
        {
            var comprasDelInsumo = compras.Where(c => c.IngredientId == receta.InventoryItemId).ToList();
            if (comprasDelInsumo.Count == 0)
            {
                sinCompras.Add(receta.InventoryItemId);
                continue;
            }

            decimal costoUnitarioInsumoBs = CalcularCostoUnitarioInsumoBs(comprasDelInsumo, tasaSegura);
            costoUnitarioPlatoBs += costoUnitarioInsumoBs * receta.CantidadRequerida;
        }

        decimal totalLineaBs = Math.Round(costoUnitarioPlatoBs * cantidadPlatos, 4);

        if (totalLineaBs <= 0m && sinCompras.Count > 0)
            return (0m, $"Insumos sin compras registradas (IDs: {string.Join(", ", sinCompras)}).");

        return (totalLineaBs, "OK");
    }

    public async Task<decimal> CalcularCostoEstimadoLineaBsAsync(int menuItemId, int cantidadPlatos, decimal tasaRespaldo = 1m)
    {
        var (costo, _) = await CalcularCostoEstimadoConDiagnosticoAsync(menuItemId, cantidadPlatos, tasaRespaldo);
        return costo;
    }

    // ==================== PEDIDOS Y DESCUENTO DE STOCK ====================
    public async Task<int> SaveOrderAsync(Order order)
    {
        await Init();
        order.Fecha = order.Fecha == default ? DateTime.Now : order.Fecha;
        if (string.IsNullOrWhiteSpace(order.Estado))
            order.Estado = "Completado";

        return await _database.InsertAsync(order);
    }

    public async Task<int> SaveOrderDetailAsync(OrderDetail detail)
    {
        await Init();
        return await _database.InsertAsync(detail);
    }

    public async Task<List<Order>> GetOrdersAsync()
    {
        await Init();
        return await _database.Table<Order>().OrderByDescending(o => o.Fecha).ToListAsync();
    }

    public async Task<List<OrderDetail>> GetOrderDetailsAsync(int orderId)
    {
        await Init();
        return await _database.Table<OrderDetail>()
            .Where(d => d.OrderId == orderId)
            .ToListAsync();
    }

    public async Task<List<OrderDetail>> GetOrderDetailsByOrderIdAsync(int orderId) => await GetOrderDetailsAsync(orderId);

    public async Task<(bool Success, string Message, List<string> LowStockAlerts)> ConfirmarPedidoYDescontarStockAsync(
        Order order,
        IEnumerable<OrderDetail> details,
        decimal tasaVentaActual = 1m)
    {
        await Init();

        var detallesLista = details?.ToList() ?? new List<OrderDetail>();
        if (!detallesLista.Any())
        {
            return (false, "El pedido no tiene platos agregados.", new List<string>());
        }

        decimal tasaVentaSegura = tasaVentaActual > 0m
            ? tasaVentaActual
            : (order.TasaCambioVES > 0m ? order.TasaCambioVES : 1m);

        // 1. Acumular consumo total por InventoryItemId según recetas de cada plato vendido
        var consumoPorIngrediente = new Dictionary<int, decimal>();

        foreach (var detail in detallesLista)
        {
            var recetas = await GetRecipesByMenuItemIdAsync(detail.MenuItemId);
            foreach (var receta in recetas)
            {
                decimal consumoTotal = receta.CantidadRequerida * detail.Cantidad;
                if (consumoPorIngrediente.ContainsKey(receta.InventoryItemId))
                    consumoPorIngrediente[receta.InventoryItemId] += consumoTotal;
                else
                    consumoPorIngrediente[receta.InventoryItemId] = consumoTotal;
            }
        }

        // 2. Verificar existencia y stock suficiente antes de guardar o descontar
        var itemsParaActualizar = new List<(InventoryItem Item, float NuevoStock)>();

        foreach (var kvp in consumoPorIngrediente)
        {
            var item = await GetInventoryItemByIdAsync(kvp.Key);
            if (item == null)
            {
                return (false, $"No se encontró un insumo del inventario (ID {kvp.Key}).", new List<string>());
            }

            decimal disponible = (decimal)item.StockActual;
            if (disponible < kvp.Value)
            {
                return (
                    false,
                    $"Stock insuficiente de '{item.Nombre}': disponible {disponible:0.##} {item.UnidadMedida}, necesario {kvp.Value:0.##} {item.UnidadMedida}.",
                    new List<string>()
                );
            }

            float nuevoStock = (float)(disponible - kvp.Value);
            itemsParaActualizar.Add((item, nuevoStock));
        }

        // 3. Calcular total, guardar pedido y detalles con CostoEstimadoVES y TasaCambioVES
        order.Fecha = DateTime.Now;
        order.TotalUSD = detallesLista.Sum(d => d.PrecioVentaUSD * d.Cantidad);
        order.TasaCambioVES = tasaVentaSegura;
        if (string.IsNullOrWhiteSpace(order.Estado))
            order.Estado = "Completado";

        await SaveOrderAsync(order);

        var avisosCosto = new List<string>();

        foreach (var detail in detallesLista)
        {
            detail.OrderId = order.Id;
            detail.TasaCambioVES = tasaVentaSegura;

            var (costoCalculadoBs, diagnostico) = await CalcularCostoEstimadoConDiagnosticoAsync(
                detail.MenuItemId,
                detail.Cantidad,
                tasaVentaSegura);

            if (costoCalculadoBs > 0m)
            {
                detail.CostoEstimadoVES = costoCalculadoBs;
            }
            else if (detail.CostoEstimadoVES <= 0m)
            {
                avisosCosto.Add($"• Plato #{detail.MenuItemId}: {diagnostico}");
            }

            await SaveOrderDetailAsync(detail);
        }

        // 4. Descontar del almacén y detectar alertas de stock mínimo
        var alertasStockBajo = new List<string>();

        foreach (var (item, nuevoStock) in itemsParaActualizar)
        {
            item.StockActual = nuevoStock;
            await UpdateInventoryItemAsync(item);

            if (item.StockActual <= item.StockMinimo)
            {
                alertasStockBajo.Add($"• {item.Nombre}: quedan {item.StockActual:0.##} {item.UnidadMedida} (mínimo: {item.StockMinimo:0.##})");
            }
        }

        decimal totalBs = order.TotalUSD * tasaVentaSegura;
        decimal costoTotalPedidoBs = detallesLista.Sum(d => d.CostoEstimadoVES);
        string mensaje = $"Pedido #{order.Id} confirmado por ${order.TotalUSD:F2} USD (Bs. {totalBs:F2}).\nCosto estimado insumos: Bs. {costoTotalPedidoBs:F2}.";

        if (avisosCosto.Count > 0)
        {
            mensaje += "\n\nℹ️ Costo en Bs. 0 en:\n" + string.Join("\n", avisosCosto);
        }

        if (alertasStockBajo.Count > 0)
        {
            mensaje += "\n\n⚠️ Alertas de stock bajo/mínimo:\n" + string.Join("\n", alertasStockBajo);
        }

        return (true, mensaje, alertasStockBajo);
    }

    // ==================== ESTADÍSTICAS Y GANANCIAS (CÁLCULO EN BOLÍVARES) ====================
    public sealed class EstadisticaGananciaDto
    {
        public decimal TasaAplicada { get; set; }
        public decimal VentaTotalBs { get; set; }
        public decimal CostoTotalBs { get; set; }
        public decimal GananciaTotalBs => VentaTotalBs - CostoTotalBs;

        public decimal VentaTotalUSD { get; set; }
        public decimal CostoTotalUSD { get; set; }
        public decimal GananciaTotalUSD => VentaTotalUSD - CostoTotalUSD;

        public List<DetalleGananciaPlatoDto> PorPlato { get; set; } = new();
    }

    public sealed class DetalleGananciaPlatoDto
    {
        public int PlatoId { get; set; }
        public string NombrePlato { get; set; } = string.Empty;
        public int UnidadesVendidas { get; set; }

        public decimal VentaTotalBs { get; set; }
        public decimal CostoTotalBs { get; set; }
        public decimal GananciaBs => VentaTotalBs - CostoTotalBs;

        public decimal VentaTotalUSD { get; set; }
        public decimal CostoTotalUSD { get; set; }
        public decimal GananciaUSD => VentaTotalUSD - CostoTotalUSD;
    }

    public async Task<EstadisticaGananciaDto> ObtenerEstadisticasGananciasAsync(
        decimal tasaDelDia,
        DateTime? desde = null,
        DateTime? hasta = null)
    {
        await Init();

        decimal tasaRespaldo = tasaDelDia > 0m ? tasaDelDia : 1m;
        var platos = (await GetPlatosAsync()).ToDictionary(p => p.Id);
        var compras = await GetPurchasesAsync();
        var ordenes = await GetOrdersAsync();

        if (desde.HasValue)
            ordenes = ordenes.Where(o => o.Fecha >= desde.Value).ToList();

        if (hasta.HasValue)
            ordenes = ordenes.Where(o => o.Fecha <= hasta.Value).ToList();

        var costoUnitarioPorPlatoBs = new Dictionary<int, decimal>();
        foreach (var plato in platos.Values)
        {
            var recetas = await GetRecipesByMenuItemIdAsync(plato.Id);
            decimal costoPlatoBs = 0m;
            foreach (var r in recetas)
            {
                var comprasInsumo = compras.Where(c => c.IngredientId == r.InventoryItemId);
                decimal costoUnitInsumoBs = CalcularCostoUnitarioInsumoBs(comprasInsumo, tasaRespaldo);
                costoPlatoBs += r.CantidadRequerida * costoUnitInsumoBs;
            }
            costoUnitarioPorPlatoBs[plato.Id] = costoPlatoBs;
        }

        var acumuladoPorPlato = new Dictionary<int, DetalleGananciaPlatoDto>();

        foreach (var orden in ordenes)
        {
            var detalles = await GetOrderDetailsAsync(orden.Id);
            foreach (var det in detalles)
            {
                platos.TryGetValue(det.MenuItemId, out var platoInfo);

                decimal tasaVentaLinea = det.TasaCambioVES > 0m
                    ? det.TasaCambioVES
                    : (orden.TasaCambioVES > 0m ? orden.TasaCambioVES : tasaRespaldo);

                decimal ventaLineaUSD = det.PrecioVentaUSD * det.Cantidad;
                decimal ventaLineaBs = ventaLineaUSD * tasaVentaLinea;

                decimal costoLineaBs = det.CostoEstimadoVES > 0m
                    ? det.CostoEstimadoVES
                    : (costoUnitarioPorPlatoBs.TryGetValue(det.MenuItemId, out decimal cuBs) ? cuBs * det.Cantidad : 0m);

                decimal costoLineaUSD = tasaVentaLinea > 0m ? (costoLineaBs / tasaVentaLinea) : 0m;

                if (!acumuladoPorPlato.TryGetValue(det.MenuItemId, out var fila))
                {
                    fila = new DetalleGananciaPlatoDto
                    {
                        PlatoId = det.MenuItemId,
                        NombrePlato = platoInfo?.Nombre ?? $"Plato #{det.MenuItemId}"
                    };
                    acumuladoPorPlato[det.MenuItemId] = fila;
                }

                fila.UnidadesVendidas += det.Cantidad;
                fila.VentaTotalBs += ventaLineaBs;
                fila.CostoTotalBs += costoLineaBs;
                fila.VentaTotalUSD += ventaLineaUSD;
                fila.CostoTotalUSD += costoLineaUSD;
            }
        }

        var listaPlatos = acumuladoPorPlato.Values
            .OrderByDescending(x => x.GananciaBs)
            .ToList();

        return new EstadisticaGananciaDto
        {
            TasaAplicada = tasaRespaldo,
            VentaTotalBs = listaPlatos.Sum(x => x.VentaTotalBs),
            CostoTotalBs = listaPlatos.Sum(x => x.CostoTotalBs),
            VentaTotalUSD = listaPlatos.Sum(x => x.VentaTotalUSD),
            CostoTotalUSD = listaPlatos.Sum(x => x.CostoTotalUSD),
            PorPlato = listaPlatos
        };
    }
    // ==================== REINICIAR BASE DE DATOS A CERO ====================
    public async Task<(bool Success, string Message)> ReiniciarBaseDeDatosACeroAsync()
    {
        try
        {
            if (_database != null)
            {
                await _database.CloseAsync();
                _database = null;
            }

            _isInitialized = false;

            var databasePath = Path.Combine(FileSystem.AppDataDirectory, "FastFoodBusiness.db3");
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }

            // Re-inicializa todas las tablas limpias con el esquema actualizado
            await Init();

            return (true, "Base de datos reiniciada a cero correctamente. Todas las tablas y estadísticas están limpias.");
        }
        catch (Exception ex)
        {
            return (false, $"No se pudo reiniciar la base de datos: {ex.Message}");
        }
    }
}