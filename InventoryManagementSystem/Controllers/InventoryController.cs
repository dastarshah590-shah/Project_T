using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.Services;
using InventoryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class InventoryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IInventoryTransactionService _transactionService;

    public InventoryController(
        ApplicationDbContext context,
        IInventoryTransactionService transactionService)
    {
        _context = context;
        _transactionService = transactionService;
    }

    public async Task<IActionResult> Index()
    {
        var stockLevels = await _context.InventoryStockLevels
            .Include(stock => stock.Product)
            .Include(stock => stock.Warehouse)
            .OrderBy(stock => stock.Product!.ProductNumber)
            .ThenBy(stock => stock.Warehouse!.WarehouseCode)
            .ToListAsync();

        var viewModel = new InventoryDashboardViewModel
        {
            TotalProducts = await _context.InventoryProducts.CountAsync(product => product.IsActive),
            TotalWarehouses = await _context.InventoryWarehouses.CountAsync(warehouse => warehouse.IsActive),
            TotalOnHand = stockLevels.Sum(stock => stock.QuantityOnHand),
            TotalStockValue = stockLevels.Sum(stock => stock.QuantityOnHand * (stock.Product?.StandardCost ?? 0)),
            LowStockItems = stockLevels.Count(stock => stock.IsBelowReorderPoint),
            LowStockLevels = stockLevels
                .Where(stock => stock.IsBelowReorderPoint)
                .OrderBy(stock => stock.QuantityOnHand)
                .Take(6)
                .ToList(),
            RecentTransactions = await _context.InventoryTransactions
                .Include(transaction => transaction.Product)
                .Include(transaction => transaction.Warehouse)
                .OrderByDescending(transaction => transaction.TransactionDate)
                .ThenByDescending(transaction => transaction.InventoryTransactionId)
                .Take(6)
                .ToListAsync(),
            RecentActivities = await _context.InventoryActivityLogs
                .OrderByDescending(activity => activity.CreatedAt)
                .Take(6)
                .ToListAsync()
        };

        return View(viewModel);
    }

    public async Task<IActionResult> Products(string? searchString)
    {
        ViewData["CurrentFilter"] = searchString;

        var products = _context.InventoryProducts
            .Include(product => product.StockLevels)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var normalizedSearch = searchString.Trim();
            products = products.Where(product =>
                product.ProductNumber.Contains(normalizedSearch) ||
                product.ProductName.Contains(normalizedSearch) ||
                (product.Category != null && product.Category.Contains(normalizedSearch)) ||
                (product.D365ItemNumber != null && product.D365ItemNumber.Contains(normalizedSearch)));
        }

        return View(await products
            .OrderBy(product => product.ProductNumber)
            .ToListAsync());
    }

    public IActionResult CreateProduct()
    {
        return View(new InventoryProduct());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(
        [Bind("ProductNumber,ProductName,Category,Unit,ReorderPoint,StandardCost,D365ItemNumber,IsActive")] InventoryProduct product)
    {
        NormalizeProduct(product);

        if (await ProductNumberExistsAsync(product.ProductNumber))
        {
            ModelState.AddModelError(nameof(InventoryProduct.ProductNumber), "A product with this number already exists.");
        }

        if (ModelState.IsValid)
        {
            product.SyncStatus = "Pending";
            _context.InventoryProducts.Add(product);
            await _context.SaveChangesAsync();
            AddActivity("Product Created", $"Product {product.ProductNumber} was added.", nameof(InventoryProduct), product.InventoryProductId);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Products));
        }

        return View(product);
    }

    public async Task<IActionResult> EditProduct(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var product = await _context.InventoryProducts.FindAsync(id);

        if (product is null)
        {
            return NotFound();
        }

        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(
        int id,
        [Bind("InventoryProductId,ProductNumber,ProductName,Category,Unit,ReorderPoint,StandardCost,D365ItemNumber,SyncStatus,LastSyncedAt,IsActive")] InventoryProduct product)
    {
        if (id != product.InventoryProductId)
        {
            return NotFound();
        }

        NormalizeProduct(product);

        if (await ProductNumberExistsAsync(product.ProductNumber, product.InventoryProductId))
        {
            ModelState.AddModelError(nameof(InventoryProduct.ProductNumber), "A product with this number already exists.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                product.SyncStatus = "Pending";
                _context.Update(product);
                AddActivity("Product Updated", $"Product {product.ProductNumber} was updated.", nameof(InventoryProduct), product.InventoryProductId);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await ProductExistsAsync(product.InventoryProductId))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Products));
        }

        return View(product);
    }

    public async Task<IActionResult> DeleteProduct(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var product = await _context.InventoryProducts
            .Include(item => item.StockLevels)
            .Include(item => item.InventoryTransactions)
            .FirstOrDefaultAsync(item => item.InventoryProductId == id);

        if (product is null)
        {
            return NotFound();
        }

        return View(product);
    }

    [HttpPost, ActionName("DeleteProduct")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProductConfirmed(int id)
    {
        var product = await _context.InventoryProducts
            .Include(item => item.StockLevels)
            .Include(item => item.InventoryTransactions)
            .FirstOrDefaultAsync(item => item.InventoryProductId == id);

        if (product is not null)
        {
            if (product.StockLevels.Any() || product.InventoryTransactions.Any())
            {
                product.IsActive = false;
                product.SyncStatus = "Pending";
                AddActivity("Product Deactivated", $"Product {product.ProductNumber} was deactivated because inventory history exists.", nameof(InventoryProduct), product.InventoryProductId);
            }
            else
            {
                _context.InventoryProducts.Remove(product);
                AddActivity("Product Deleted", $"Product {product.ProductNumber} was deleted.", nameof(InventoryProduct), product.InventoryProductId);
            }

            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncProduct(int id)
    {
        var product = await _context.InventoryProducts.FindAsync(id);

        if (product is not null)
        {
            product.SyncStatus = "Synced";
            product.LastSyncedAt = DateTime.UtcNow;
            AddActivity("Product Synced", $"Product {product.ProductNumber} was marked synced with D365 F&O.", nameof(InventoryProduct), product.InventoryProductId);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Warehouses()
    {
        return View(await _context.InventoryWarehouses
            .Include(warehouse => warehouse.StockLevels)
            .OrderBy(warehouse => warehouse.WarehouseCode)
            .ToListAsync());
    }

    public IActionResult CreateWarehouse()
    {
        return View(new InventoryWarehouse());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateWarehouse(
        [Bind("WarehouseCode,WarehouseName,Location,D365WarehouseId,IsActive")] InventoryWarehouse warehouse)
    {
        NormalizeWarehouse(warehouse);

        if (await WarehouseCodeExistsAsync(warehouse.WarehouseCode))
        {
            ModelState.AddModelError(nameof(InventoryWarehouse.WarehouseCode), "A warehouse with this code already exists.");
        }

        if (ModelState.IsValid)
        {
            warehouse.SyncStatus = "Pending";
            _context.InventoryWarehouses.Add(warehouse);
            await _context.SaveChangesAsync();
            AddActivity("Warehouse Created", $"Warehouse {warehouse.WarehouseCode} was added.", nameof(InventoryWarehouse), warehouse.InventoryWarehouseId);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Warehouses));
        }

        return View(warehouse);
    }

    public async Task<IActionResult> EditWarehouse(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var warehouse = await _context.InventoryWarehouses.FindAsync(id);

        if (warehouse is null)
        {
            return NotFound();
        }

        return View(warehouse);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditWarehouse(
        int id,
        [Bind("InventoryWarehouseId,WarehouseCode,WarehouseName,Location,D365WarehouseId,SyncStatus,LastSyncedAt,IsActive")] InventoryWarehouse warehouse)
    {
        if (id != warehouse.InventoryWarehouseId)
        {
            return NotFound();
        }

        NormalizeWarehouse(warehouse);

        if (await WarehouseCodeExistsAsync(warehouse.WarehouseCode, warehouse.InventoryWarehouseId))
        {
            ModelState.AddModelError(nameof(InventoryWarehouse.WarehouseCode), "A warehouse with this code already exists.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                warehouse.SyncStatus = "Pending";
                _context.Update(warehouse);
                AddActivity("Warehouse Updated", $"Warehouse {warehouse.WarehouseCode} was updated.", nameof(InventoryWarehouse), warehouse.InventoryWarehouseId);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await WarehouseExistsAsync(warehouse.InventoryWarehouseId))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Warehouses));
        }

        return View(warehouse);
    }

    public async Task<IActionResult> DeleteWarehouse(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var warehouse = await _context.InventoryWarehouses
            .Include(item => item.StockLevels)
            .Include(item => item.InventoryTransactions)
            .FirstOrDefaultAsync(item => item.InventoryWarehouseId == id);

        if (warehouse is null)
        {
            return NotFound();
        }

        return View(warehouse);
    }

    [HttpPost, ActionName("DeleteWarehouse")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteWarehouseConfirmed(int id)
    {
        var warehouse = await _context.InventoryWarehouses
            .Include(item => item.StockLevels)
            .Include(item => item.InventoryTransactions)
            .FirstOrDefaultAsync(item => item.InventoryWarehouseId == id);

        if (warehouse is not null)
        {
            if (warehouse.StockLevels.Any() || warehouse.InventoryTransactions.Any())
            {
                warehouse.IsActive = false;
                warehouse.SyncStatus = "Pending";
                AddActivity("Warehouse Deactivated", $"Warehouse {warehouse.WarehouseCode} was deactivated because inventory history exists.", nameof(InventoryWarehouse), warehouse.InventoryWarehouseId);
            }
            else
            {
                _context.InventoryWarehouses.Remove(warehouse);
                AddActivity("Warehouse Deleted", $"Warehouse {warehouse.WarehouseCode} was deleted.", nameof(InventoryWarehouse), warehouse.InventoryWarehouseId);
            }

            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Warehouses));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncWarehouse(int id)
    {
        var warehouse = await _context.InventoryWarehouses.FindAsync(id);

        if (warehouse is not null)
        {
            warehouse.SyncStatus = "Synced";
            warehouse.LastSyncedAt = DateTime.UtcNow;
            AddActivity("Warehouse Synced", $"Warehouse {warehouse.WarehouseCode} was marked synced with D365 F&O.", nameof(InventoryWarehouse), warehouse.InventoryWarehouseId);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Warehouses));
    }

    public async Task<IActionResult> Transactions()
    {
        return View(await _context.InventoryTransactions
            .Include(transaction => transaction.Product)
            .Include(transaction => transaction.Warehouse)
            .OrderByDescending(transaction => transaction.TransactionDate)
            .ThenByDescending(transaction => transaction.InventoryTransactionId)
            .ToListAsync());
    }

    public async Task<IActionResult> CreateTransaction()
    {
        await PopulateTransactionFormAsync();
        return View(new InventoryTransaction { TransactionDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTransaction(
        [Bind("InventoryProductId,InventoryWarehouseId,TransactionType,TransactionDate,Quantity,ReferenceNumber,Source,D365Voucher,Notes")] InventoryTransaction transaction)
    {
        if (!InventoryTransactionTypes.IsSupported(transaction.TransactionType))
        {
            ModelState.AddModelError(nameof(InventoryTransaction.TransactionType), "Choose a supported transaction type.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                await _transactionService.RecordTransactionAsync(transaction, User.Identity?.Name ?? "System");
                return RedirectToAction(nameof(Transactions));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await PopulateTransactionFormAsync(
            transaction.InventoryProductId,
            transaction.InventoryWarehouseId,
            transaction.TransactionType);
        return View(transaction);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncTransaction(int id)
    {
        var transaction = await _context.InventoryTransactions
            .Include(item => item.Product)
            .FirstOrDefaultAsync(item => item.InventoryTransactionId == id);

        if (transaction is not null)
        {
            transaction.SyncStatus = "Synced";
            transaction.D365Voucher = string.IsNullOrWhiteSpace(transaction.D365Voucher)
                ? $"INV-{transaction.InventoryTransactionId:000000}"
                : transaction.D365Voucher;
            AddActivity(
                "Transaction Synced",
                $"Transaction {transaction.InventoryTransactionId} for {transaction.Product?.ProductNumber ?? "inventory"} was marked synced with D365 F&O.",
                nameof(InventoryTransaction),
                transaction.InventoryTransactionId);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Transactions));
    }

    public async Task<IActionResult> Activity()
    {
        return View(await _context.InventoryActivityLogs
            .OrderByDescending(activity => activity.CreatedAt)
            .ToListAsync());
    }

    private async Task PopulateTransactionFormAsync(
        int? selectedProductId = null,
        int? selectedWarehouseId = null,
        string? selectedTransactionType = null)
    {
        var products = await _context.InventoryProducts
            .Where(product => product.IsActive)
            .OrderBy(product => product.ProductNumber)
            .ToListAsync();
        var warehouses = await _context.InventoryWarehouses
            .Where(warehouse => warehouse.IsActive)
            .OrderBy(warehouse => warehouse.WarehouseCode)
            .ToListAsync();

        ViewBag.InventoryProductId = new SelectList(products, "InventoryProductId", "DisplayName", selectedProductId);
        ViewBag.InventoryWarehouseId = new SelectList(warehouses, "InventoryWarehouseId", "DisplayName", selectedWarehouseId);
        ViewBag.TransactionType = new SelectList(InventoryTransactionTypes.All, selectedTransactionType);
    }

    private async Task<bool> ProductExistsAsync(int id)
    {
        return await _context.InventoryProducts.AnyAsync(product => product.InventoryProductId == id);
    }

    private async Task<bool> ProductNumberExistsAsync(string productNumber, int? existingProductId = null)
    {
        return await _context.InventoryProducts.AnyAsync(product =>
            product.ProductNumber == productNumber &&
            (!existingProductId.HasValue || product.InventoryProductId != existingProductId.Value));
    }

    private async Task<bool> WarehouseExistsAsync(int id)
    {
        return await _context.InventoryWarehouses.AnyAsync(warehouse => warehouse.InventoryWarehouseId == id);
    }

    private async Task<bool> WarehouseCodeExistsAsync(string warehouseCode, int? existingWarehouseId = null)
    {
        return await _context.InventoryWarehouses.AnyAsync(warehouse =>
            warehouse.WarehouseCode == warehouseCode &&
            (!existingWarehouseId.HasValue || warehouse.InventoryWarehouseId != existingWarehouseId.Value));
    }

    private void AddActivity(string activityType, string description, string entityName, int? entityId)
    {
        _context.InventoryActivityLogs.Add(new InventoryActivityLog
        {
            ActivityType = activityType,
            Description = description,
            EntityName = entityName,
            EntityId = entityId,
            UserName = User.Identity?.Name ?? "System",
            CreatedAt = DateTime.UtcNow
        });
    }

    private static void NormalizeProduct(InventoryProduct product)
    {
        product.ProductNumber = (product.ProductNumber ?? string.Empty).Trim().ToUpperInvariant();
        product.ProductName = (product.ProductName ?? string.Empty).Trim();
        product.Category = string.IsNullOrWhiteSpace(product.Category) ? null : product.Category.Trim();
        product.Unit = string.IsNullOrWhiteSpace(product.Unit) ? "pcs" : product.Unit.Trim();
        product.D365ItemNumber = string.IsNullOrWhiteSpace(product.D365ItemNumber)
            ? null
            : product.D365ItemNumber.Trim().ToUpperInvariant();
    }

    private static void NormalizeWarehouse(InventoryWarehouse warehouse)
    {
        warehouse.WarehouseCode = (warehouse.WarehouseCode ?? string.Empty).Trim().ToUpperInvariant();
        warehouse.WarehouseName = (warehouse.WarehouseName ?? string.Empty).Trim();
        warehouse.Location = string.IsNullOrWhiteSpace(warehouse.Location) ? null : warehouse.Location.Trim();
        warehouse.D365WarehouseId = string.IsNullOrWhiteSpace(warehouse.D365WarehouseId)
            ? null
            : warehouse.D365WarehouseId.Trim().ToUpperInvariant();
    }
}
