using System.Text.Json.Serialization;

namespace CoffeeShopApi.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        [JsonIgnore] // інакше Order і OrderItem зациклюються в JSON
        public Order Order { get; set; } = null!; 

        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}