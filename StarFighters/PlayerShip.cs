namespace StarWarsChronicles
{
    public class PlayerShip : GameObject
    {
        public int HP, MaxHP; public double Speed; public int FireRate, FireCooldown;
        public bool HasDoubleShot; public int ShieldHP, MaxShieldHP = 100;
        public bool IsInvincible; public int InvincibleTimer;
        public double SpeedMultiplier = 1.0; public int SpeedTimer, DoubleShotTimer;
        public PlayerShip(ShipData d)
        { Width=108; Height=78; MaxHP=d.MaxHP; HP=MaxHP; Speed=d.Speed; FireRate=d.FireRate; }
    }
}
