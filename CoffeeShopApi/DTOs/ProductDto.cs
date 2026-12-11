using System.ComponentModel.DataAnnotations;

namespace CoffeeShopApi.DTOs
{
    public class ProductDto
    {
        [Required, StringLength(60, MinimumLength = 2, ErrorMessage = "Назва має містити від 2 до 60 символів")]
        public string Name { get; set; } = "";

        [Range(0.01, 10000, ErrorMessage = "Ціна має бути від 0,01 до 10000 грн")]
        public decimal Price { get; set; }

        [StringLength(200)]
        public string Description { get; set; } = "";

        public bool IsAvailable { get; set; } = true;
    }
}
