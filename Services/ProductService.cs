using System.Collections.Generic;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.Services
{
    public class ProductService
    {
        private readonly ProductDAO products;
        public ProductService() : this(new ProductDAO()) { }
        public ProductService(ProductDAO products) { this.products=products; }
        public IList<Category> Categories(bool activeOnly) { return products.Categories(activeOnly); }
        public IList<Product> List(bool availableOnly) { return products.List(availableOnly); }
        public Product Get(int id) { return products.Get(id); }
        public int Save(Product product)
        {
            if(product.Price!=decimal.Truncate(product.Price)) throw new System.InvalidOperationException("Giá bán VND phải là số nguyên.");
            return products.Save(product);
        }
        public bool Delete(int id) { return products.Delete(id); }
        public bool SaveCategory(Category category) { return products.SetCategory(category); }
    }
}
