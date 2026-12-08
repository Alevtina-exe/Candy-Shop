namespace WEB_453502_OGIENKO.Domain.Entities
{
    public class Cart
    {
        public Cart() { }
        public Dictionary<int, CartItem> CartItems { get; set; } = new();
        public virtual void AddToCart(GummiCandy candy)
        {
            if (CartItems.ContainsKey(candy.Id))
            {
                CartItems[candy.Id].Amount++;
            }
            else
            {
                CartItems[candy.Id] = new CartItem(candy);
            }
        }
        public virtual void RemoveItems(int id)
        {
            CartItems.Remove(id);
        }
        public virtual void ClearAll()
        {
            CartItems.Clear();
        }
        public int Count
        {
            get { return CartItems.Sum(item => item.Value.Amount); }
        }
        public decimal TotalPrice
        {
            get
            {
                return CartItems.Sum(item => item.Value.Item.Price * item.Value.Amount);
            }
        }
    }
}
