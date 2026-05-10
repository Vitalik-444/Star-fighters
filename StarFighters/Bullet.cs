namespace StarWarsChronicles
{
    public class Bullet : GameObject
    {
        public double SpeedX, SpeedY; public bool IsPlayerBullet; public int Damage = 1;
        public Bullet(double x, double y, double sx, double sy, bool p)
        { X=x;Y=y;SpeedX=sx;SpeedY=sy;IsPlayerBullet=p; Width=p?22:14; Height=5; }
    }
}
