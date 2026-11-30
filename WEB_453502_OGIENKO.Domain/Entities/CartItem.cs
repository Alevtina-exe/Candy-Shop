namespace WEB_453502_OGIENKO.Domain.Entities
{
    public class CartItem
    {
        public CartItem()
        {
        }
        public CartItem(GummiCandy item)
        {
            Item = item;
            Amount = 1;
        }
        public GummiCandy Item { get; set; }
        public int Amount { get; set; }
    }
}
