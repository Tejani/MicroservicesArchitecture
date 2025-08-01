using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.API.Dto;
using OrderService.Core.Entities;
using OrderService.Infrastructure.Data;

namespace OrderService.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class OrdersController : ControllerBase
{
    private readonly OrderDbContext _db;
    private readonly HttpClient _productClient;

    public OrdersController(OrderDbContext db, IHttpClientFactory httpFactory)
    {
        _db = db;
        _productClient = httpFactory.CreateClient("ProductClient");
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] OrderCreateDto dto)
    {
        // Validate product exists
        var productResp = await _productClient.GetAsync($"api/Products/{dto.ProductId}");
        if (!productResp.IsSuccessStatusCode)
            return BadRequest("Invalid product");

        var product = await productResp.Content.ReadFromJsonAsync<ProductDto>();
        if (product == null) return BadRequest("Invalid product data");

        if (dto.Quantity <= 0) return BadRequest("Quantity must be > 0");
        if (product.Stock < dto.Quantity) return BadRequest("Insufficient stock");

        var order = new Order
        {
            ProductId = dto.ProductId,
            Quantity = dto.Quantity,
            TotalPrice = product.Price * dto.Quantity
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var ord = await _db.Orders.FindAsync(id);
        if (ord == null) return NotFound();
        return Ok(ord);
    }

    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await _db.Orders.ToListAsync());
}
