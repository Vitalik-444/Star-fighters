namespace StarWarsChronicles
{
    public class HighScore
    {
        public int Score, Level, Coins; public string ShipName, DateStr;
        public HighScore(int s, int l, string ship, int c, string d)
        { Score=s; Level=l; ShipName=ship; Coins=c; DateStr=d; }
    }
}
