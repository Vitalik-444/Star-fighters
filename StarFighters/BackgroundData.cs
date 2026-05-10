namespace StarWarsChronicles
{
    public class BackgroundData
    {
        public BackgroundType Type; public string Name, ImageUrl;
        public int ShopCost; public bool IsUnlocked;
        public BackgroundData(BackgroundType t, string n, string url, int cost, bool u = true)
        { Type=t; Name=n; ImageUrl=url; ShopCost=cost; IsUnlocked=u; }
    }
}
