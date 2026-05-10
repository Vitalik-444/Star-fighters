namespace StarWarsChronicles
{
    public class PowerUp : GameObject
    {
        public PowerUpType Type; public double Speed = -2;
        public PowerUp(PowerUpType t, double x, double y)
        { Type=t;X=x;Y=y;Width=30;Height=30; }
    }
}
