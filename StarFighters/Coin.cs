namespace StarWarsChronicles
{
    public class Coin : GameObject
    {
        public double Speed = -2.5; public int Value;
        public Coin(double x, double y, int v = 1) { X=x;Y=y;Value=v;Width=20;Height=20; }
    }
}
