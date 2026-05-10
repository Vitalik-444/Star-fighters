namespace StarWarsChronicles
{
    public class ShipData
    {
        public ShipType Type; public string Name, Description, ImageUrl;
        public int MaxHP, ShopCost; public double Speed; public int FireRate; public bool IsUnlocked;
        public ShipData(ShipType t, string n, string d, string url, int hp, double spd, int fr, int cost, bool unlocked = true)
        { Type=t; Name=n; Description=d; ImageUrl=url; MaxHP=hp; Speed=spd; FireRate=fr; ShopCost=cost; IsUnlocked=unlocked; }
    }
}
