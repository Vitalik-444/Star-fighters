namespace StarWarsChronicles
{
    public class ShopItem
    {
        public string Id, Name, Description, Emoji;
        public int Cost; public bool IsPurchased;
        public Action OnBuy;
        public ShopItem(string id, string n, string d, string e, int c)
        { Id=id; Name=n; Description=d; Emoji=e; Cost=c; }
    }
}
