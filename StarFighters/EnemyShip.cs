namespace StarWarsChronicles
{
    public class EnemyShip : GameObject
    {
        public EnemyType Type; public int HP, MaxHP; public double SpeedX, SpeedY;
        public int ScoreValue, CoinValue, FireCooldown, FireRate;
        public double WaveAmplitude, WaveFreq; public int Tick;
        static readonly Random R = new Random();
        public EnemyShip(EnemyType type)
        {
            Type = type;
            switch (type)
            {
                case EnemyType.TieBasic:
                    MaxHP=1;HP=1;SpeedX=-3;ScoreValue=100;CoinValue=5;FireRate=80;Width=76;Height=58; break;
                case EnemyType.TieInterceptor:
                    MaxHP=2;HP=2;SpeedX=-4.5;ScoreValue=200;CoinValue=10;FireRate=50;Width=84;Height=62; break;
                case EnemyType.TieBomber:
                    MaxHP=4;HP=4;SpeedX=-2;ScoreValue=300;CoinValue=20;FireRate=100;Width=94;Height=70;
                    WaveAmplitude=30;WaveFreq=0.05; break;
                case EnemyType.StarDestroyer:
                    MaxHP=20;HP=20;SpeedX=-1;ScoreValue=1000;CoinValue=80;FireRate=30;Width=185;Height=95; break;
            }
            FireCooldown = R.Next(0, FireRate);
        }
    }
}
