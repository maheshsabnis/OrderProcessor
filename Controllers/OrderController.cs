using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderProcessor.Data;
using OrderProcessor.Models;

namespace OrderProcessor.Controllers;

public class OrderController : Controller
{
    private readonly AppDbContext _context;

    public OrderController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /Order or /Order/Index?status=All
    public async Task<IActionResult> Index(string status = "All")
    {
        var query = _context.Orders.AsQueryable();

        if (status != "All")
            query = query.Where(o => o.OrderStatus == status);

        var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();

        ViewBag.CurrentStatus = status;
        ViewBag.StatusCounts = new Dictionary<string, int>
        {
            ["All"] = await _context.Orders.CountAsync(),
            ["Pending"] = await _context.Orders.CountAsync(o => o.OrderStatus == "Pending"),
            ["Approved"] = await _context.Orders.CountAsync(o => o.OrderStatus == "Approved"),
            ["Rejected"] = await _context.Orders.CountAsync(o => o.OrderStatus == "Rejected")
        };

        return View(orders);
    }

    // GET: /Order/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Order/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        var order = new Order
        {
            CustomerName = dto.CustomerName,
            ItemName = dto.ItemName,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            TotalAmount = dto.Quantity * dto.UnitPrice,
            AdvancePaid = dto.AdvancePaid,
            OrderStatus = "Pending",
            OrderDate = DateTime.Now
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Order #{order.OrderId} created successfully. Total: {order.TotalAmount:C}";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Order/BatchCreate
    public IActionResult BatchCreate()
    {
        return View();
    }

    // POST: /Order/BatchCreate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BatchCreate(List<OrderDto> orders)
    {
        if (orders == null || orders.Count == 0)
        {
            ModelState.AddModelError("", "Please add at least one order.");
            return View();
        }

        var newOrders = orders.Select(dto => new Order
        {
            CustomerName = dto.CustomerName,
            ItemName = dto.ItemName,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            TotalAmount = dto.Quantity * dto.UnitPrice,
            AdvancePaid = dto.AdvancePaid,
            OrderStatus = "Pending",
            OrderDate = DateTime.Now
        }).ToList();

        _context.Orders.AddRange(newOrders);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{newOrders.Count} orders created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Order/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null)
            return NotFound();

        return View(order);
    }
}
