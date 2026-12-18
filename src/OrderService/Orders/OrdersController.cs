using EventDrivenDemo.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace OrderService.Orders;

[ApiController]
[Route("api")]
public sealed class OrdersController(OrderSubmissionService orders) : ControllerBase
{
    [HttpGet("catalog")]
    public ActionResult<IReadOnlyList<CatalogItemResponse>> Catalog() =>
        Ok(DemoCatalog.Products
            .Select(product => new CatalogItemResponse(product.Sku, product.Name, product.UnitPrice, product.InitialStock))
            .ToList());

    [HttpPost("orders")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await orders.SubmitAsync(request, cancellationToken);
            return AcceptedAtAction(nameof(GetById), new { id = created.OrderId }, created);
        }
        catch (UnknownSkuException exception)
        {
            ModelState.AddModelError(nameof(CreateOrderRequest.Sku), exception.Message);
            return ValidationProblem(ModelState);
        }
    }

    [HttpGet("orders/{id:guid}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(id, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet("orders")]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> List([FromQuery] int take = 20, CancellationToken cancellationToken = default) =>
        Ok(await orders.ListAsync(take, cancellationToken));
}
