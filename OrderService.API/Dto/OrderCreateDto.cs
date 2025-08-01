namespace OrderService.API.Dto;

public record OrderCreateDto(Guid ProductId, int Quantity);
