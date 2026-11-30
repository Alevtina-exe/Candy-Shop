using WEB_453502_OGIENKO.UI.Extensions;

namespace WEB_453502_OGIENKO.UI.Services
{
    public class SessionCart : Cart
    {
        private readonly ISession _session;

        public SessionCart(ISession session)
        {
            _session = session;

            var existingCart = _session.Get<Cart>("cart");
            if (existingCart != null)
            {
                this.CartItems = existingCart.CartItems;
            }
        }

        public override void AddToCart(GummiCandy candy)
        {
            base.AddToCart(candy);
            Save();
        }

        public override void RemoveItems(int id)
        {
            base.RemoveItems(id);
            Save();
        }

        public override void ClearAll()
        {
            base.ClearAll();
            Save();
        }

        private void Save()
        {
            _session.Set<Cart>("cart", this);
        }
    }
}